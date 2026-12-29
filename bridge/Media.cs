using Windows.Media.Control;
using Manager=Windows.Media.Control.GlobalSystemMediaTransportControlsSessionManager;
using Session=Windows.Media.Control.GlobalSystemMediaTransportControlsSession;
using Windows.Storage.Streams;
using System.Drawing.Drawing2D;

sealed class Media {
    public string Title="Night Route", Artist="Uruchom Spotify", Album="", Key="", ArtId="";
    public Bitmap? Cover { get; private set; }
    byte[]? lastArtwork;
    public bool Playing,Connected,Seekable,CanShuffle,CanRepeat,Shuffled,Repeated;
    public double End=1,Position,Updated;
    public double Current=>Math.Clamp(Position+(Playing?Math.Max(0,Program.Now-Updated):0),0,End);
    Manager? manager;
    Session? session;
    bool busy;
    volatile bool changed=true;
    double nextPoll,nextArt,delay;
    public string Alert="";
    public double Until;
    public void Note(string s){Alert=s;Until=Program.Now+2.6;}
    void Change(Session sender,MediaPropertiesChangedEventArgs args)=>changed=true;
    public async void Poll(){
        if(busy||Program.Now<nextPoll)return;
        busy=true;
        try{
            manager??=await Manager.RequestAsync();
            var s=manager.GetSessions().FirstOrDefault(q=>q.SourceAppUserModelId.Contains("Spotify",StringComparison.OrdinalIgnoreCase));
            nextPoll=Program.Now+(s==null?1.4:.38);
            if(s==null){
                if(session!=null)session.MediaPropertiesChanged-=Change;
                session=null;Playing=Connected=Seekable=CanShuffle=CanRepeat=Shuffled=Repeated=false;Key=Album=ArtId="";Title="Night Route";Artist="Uruchom Spotify";ClearArt();End=1;Position=0;
                return;
            }
            if(session==null||s.SourceAppUserModelId!=session.SourceAppUserModelId||!manager.GetSessions().Contains(session)){
                if(session!=null)session.MediaPropertiesChanged-=Change;
                session=s;session.MediaPropertiesChanged+=Change;changed=true;
            }
            Connected=true;
            var b=s.GetPlaybackInfo();var t=s.GetTimelineProperties();
            if(Program.Now>=delay){
                Playing=b.PlaybackStatus==GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing;
                Seekable=b.Controls.IsPlaybackPositionEnabled;
                CanShuffle=b.Controls.IsShuffleEnabled;
                CanRepeat=b.Controls.IsRepeatEnabled;
                Shuffled=b.IsShuffleActive==true;
                Repeated=b.AutoRepeatMode!=null&&b.AutoRepeatMode!=Windows.Media.MediaPlaybackAutoRepeatMode.None;
                End=Math.Max(1,t.EndTime.TotalSeconds);
                double age=(DateTimeOffset.Now-t.LastUpdatedTime).TotalSeconds;
                Position=t.Position.TotalSeconds;Updated=Program.Now-(Playing&&age>=0&&age<End?age:0);
            }
            if(changed||Program.Now>=nextArt){
                changed=false;
                var p=await s.TryGetMediaPropertiesAsync();
                var k=p.Title+"\n"+p.Artist+"\n"+p.AlbumTitle;
                bool fresh=k!=Key;
                if(fresh){
                    Key=k;Title=p.Title;Artist=p.Artist;Album=p.AlbumTitle;ClearArt();ArtId="";
                }
                nextArt=Program.Now+(fresh?.9:Cover==null?2:6);
                if(p.Thumbnail!=null){
                    using var data=await p.Thumbnail.OpenReadAsync();
                    using var stream=data.AsStreamForRead();
                    using var encoded=new MemoryStream();
                    await stream.CopyToAsync(encoded);
                    var bytes=encoded.ToArray();
                    if(lastArtwork!=null&&bytes.AsSpan().SequenceEqual(lastArtwork))return;
                    encoded.Position=0;
                    using var bmp=new Bitmap(encoded);
                    SetArt(bmp);
                    lastArtwork=bytes;
                }
            }
        }catch(Exception e){nextPoll=Program.Now+1;Program.Log(e.Message);}
        finally{busy=false;}
    }
    int revision;
    void ClearArt(){
        Cover?.Dispose(); Cover=null; lastArtwork=null;
    }
    void SetArt(Bitmap src){
        int side=Math.Min(src.Width,src.Height);
        // Some Windows media thumbnails have black side bars. Skip only a
        // symmetric, uniformly dark margin before taking the circular crop.
        int border=0;
        for(int i=0;i<side/4;i++){
            int light=0;
            for(int j=1;j<12;j++){
                var a=src.GetPixel((src.Width-side)/2+i,src.Height*j/12);
                var b=src.GetPixel((src.Width+side)/2-i-1,src.Height*j/12);
                light=Math.Max(light,Math.Max(a.R+a.G+a.B,b.R+b.G+b.B));
            }
            if(light>54)break;
            border++;
        }
        int crop=Math.Max(1,side-border*2);
        var cover=new Bitmap(384,384,System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
        using(var g=Graphics.FromImage(cover)){
            g.InterpolationMode=InterpolationMode.HighQualityBicubic;
            g.DrawImage(src,new Rectangle(0,0,384,384),new Rectangle((src.Width-crop)/2,(src.Height-crop)/2,crop,crop),GraphicsUnit.Pixel);
        }
        Cover?.Dispose();
        Cover=cover;
        ArtId=(++revision).ToString();
        Program.Log($"art {ArtId}: {Title} / {Artist}");
    }
    readonly SemaphoreSlim queue=new(1,1);
    public async Task<bool> Command(string action,double pos=0){
        var s=session;
        if(s==null){ Note("URUCHOM SPOTIFY");return false; }
        if(action=="seek"&&!Seekable){Note("PRZEWIJANIE NIEDOSTĘPNE");return false;}
        if(action=="shuffle"&&!CanShuffle||action=="repeat"&&!CanRepeat){Note("NIEDOSTĘPNE W SPOTIFY");return false;}
        await queue.WaitAsync();
        try{
            pos=Math.Clamp(pos,0,Math.Max(0,End-.35));
            bool ok=action switch{
                "play"=>await s.TryPlayAsync(),
                "pause"=>await s.TryPauseAsync(),
                "next"=>await s.TrySkipNextAsync(),
                "shuffle"=>await s.TryChangeShuffleActiveAsync(!Shuffled),
                "repeat"=>await s.TryChangeAutoRepeatModeAsync(Repeated?Windows.Media.MediaPlaybackAutoRepeatMode.None:Windows.Media.MediaPlaybackAutoRepeatMode.List),
                "prev"=>await s.TrySkipPreviousAsync(),
                "seek"=>await s.TryChangePlaybackPositionAsync(TimeSpan.FromSeconds(pos).Ticks),
                _=>false
            };
            Program.Log($"{action} {pos:F2} {ok}");
            if(ok){
                if(action=="seek"){Position=pos; Updated=Program.Now;}
                if(action is "pause" or "play"){Position=Current; Updated=Program.Now; Playing=action=="play";}
                delay=Program.Now+.32;nextPoll=delay;
                if(action is "next" or "prev")changed=true;
            }else Note("SPOTIFY  /  BRAK ODPOWIEDZI");
            return ok;
        }catch(Exception e){Note("SPOTIFY  /  BRAK POŁĄCZENIA");Program.Log(e.Message);return false;}
        finally{queue.Release();}
    }
}







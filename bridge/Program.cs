using System.Diagnostics;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
static class Program {
    static readonly Stopwatch Watch=Stopwatch.StartNew();
    public static double Now=>Watch.Elapsed.TotalSeconds;
    public static void Log(string value){}
    [STAThread] static void Main(){
        ApplicationConfiguration.Initialize();
        Application.Run(new ControlWindow());
    }
}
sealed class ControlWindow:Form {
    readonly Media media=new();
    readonly HttpListener server=new();
    readonly string token=LoadToken();
    readonly System.Windows.Forms.Timer timer=new(){Interval=400};
    static string LoadToken(){
        string directory=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"NightRoute");
        Directory.CreateDirectory(directory);
        string path=Path.Combine(directory,"pairing-code.txt");
        if(File.Exists(path)){
            string saved=File.ReadAllText(path).Trim();
            if(saved.Length==48 && saved.All(c=>c is >= '0' and <= '9' or >= 'A' and <= 'F'))return saved;
        }
        string fresh=Convert.ToHexString(RandomNumberGenerator.GetBytes(24));
        File.WriteAllText(path,fresh);
        return fresh;
    }
    public ControlWindow(){
        Text="Night Route — moduł Spotify";
        Width=570;Height=260;StartPosition=FormStartPosition.CenterScreen;
        var explanation=new Label{Dock=DockStyle.Top,Height=62,Text="Wklej ten kod do ustawień tapety w Wallpaper Engine. Kod pozostaje taki sam po ponownym uruchomieniu.",Padding=new Padding(12)};
        var code=new TextBox{Dock=DockStyle.Top,Text=token,ReadOnly=true};
        var copy=new Button{Dock=DockStyle.Top,Height=34,Text="Kopiuj kod"};
        copy.Click+=(_,_)=>{try{Clipboard.SetText(token);copy.Text="Skopiowano";}catch(System.Runtime.InteropServices.ExternalException){MessageBox.Show(this,"Nie udało się skopiować kodu. Zaznacz go i skopiuj ręcznie.","Night Route");}};
        var status=new Label{Dock=DockStyle.Top,Height=52,Text="Moduł działa lokalnie. Zamknięcie okna wyłącza sterowanie.",Padding=new Padding(12)};
        Controls.Add(status);Controls.Add(copy);Controls.Add(code);Controls.Add(explanation);
        Shown+=(_,_)=>{timer.Tick+=(_,_)=>media.Poll();timer.Start();StartServer();};
        FormClosed+=(_,_)=>{timer.Stop();server.Close();media.Cover?.Dispose();};
    }
    async void StartServer(){
        try {
            server.Prefixes.Add("http://127.0.0.1:49173/");
            server.Start();
            while(server.IsListening){
                var context=await server.GetContextAsync();
                _=Respond(context);
            }
        }catch(ObjectDisposedException){}catch(HttpListenerException ex){
            if(!IsDisposed)MessageBox.Show(this,"Nie można uruchomić modułu sterowania. Port może być już zajęty. "+ex.Message,"Night Route",MessageBoxButtons.OK,MessageBoxIcon.Error);
        }
    }
    async Task Respond(HttpListenerContext context){
        var req=context.Request;var res=context.Response;
        var origin=req.Headers["Origin"];
        if(origin=="null"){res.Headers.Add("Access-Control-Allow-Origin","null");res.Headers.Add("Vary","Origin");}
        res.Headers.Add("Access-Control-Allow-Headers","Content-Type, X-Night-Route-Token");
        res.Headers.Add("Access-Control-Allow-Methods","POST, OPTIONS");
        if(req.Headers["Access-Control-Request-Private-Network"]=="true")res.Headers.Add("Access-Control-Allow-Private-Network","true");
        if(req.HttpMethod=="OPTIONS"){res.StatusCode=204;res.Close();return;}
        if(req.HttpMethod!="POST" || req.Headers["X-Night-Route-Token"]!=token || req.ContentLength64<0 || req.ContentLength64>512){
            res.StatusCode=403;res.Close();return;
        }
        try {
            using var reader=new StreamReader(req.InputStream,Encoding.UTF8);
            using var json=JsonDocument.Parse(await reader.ReadToEndAsync());
            string action=json.RootElement.GetProperty("action").GetString()??"";
            if(action=="status"){
                res.StatusCode=200;
            }else if(action is "play" or "pause" or "prev" or "next" or "seek" or "shuffle" or "repeat"){
                double value=action=="seek"?json.RootElement.GetProperty("position").GetDouble():0;
                if(!double.IsFinite(value))throw new FormatException();
                res.StatusCode=await media.Command(action,value)?200:409;
            }else res.StatusCode=400;
        }catch {res.StatusCode=400;}
        res.Close();
    }
}


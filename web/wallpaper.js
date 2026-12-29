'use strict';
const scene=document.querySelector('#scene'), cover=document.querySelector('#cover'), title=document.querySelector('#title'), artist=document.querySelector('#artist'), seek=document.querySelector('#seek'), ring=document.querySelector('#ring'), ctx=ring.getContext('2d'), message=document.querySelector('#message'), toggle=document.querySelector('[data-command=toggle]');
let playback=false, position=0, duration=0, updated=performance.now(), audioEnergy=0, fps=30, lastFrame=0, dragging=false, pairingCode='';
function resize(){const s=Math.min(innerWidth/1672,innerHeight/941);scene.style.transform=`translate(${(innerWidth-1672*s)/2}px,${(innerHeight-941*s)/2}px) scale(${s})`}
addEventListener('resize',resize);resize();
function mediaProperties(e){title.textContent=e.title||'Night Route';artist.textContent=e.artist||'Uruchom Spotify'}
function mediaThumbnail(e){if(e.thumbnail&&!e.thumbnail.endsWith(','))cover.src=e.thumbnail;else cover.removeAttribute('src')}
function mediaPlayback(e){const now=performance.now();if(playback&&duration>0)position=Math.min(duration,position+(now-updated)/1000);playback=e.state===window.wallpaperMediaIntegration?.PLAYBACK_PLAYING;toggle.textContent=playback?'Ⅱ':'▶';updated=now}
function mediaTimeline(e){position=e.position||0;duration=e.duration||0;updated=performance.now()}
window.wallpaperRegisterMediaPropertiesListener?.(mediaProperties);
window.wallpaperRegisterMediaThumbnailListener?.(mediaThumbnail);
window.wallpaperRegisterMediaPlaybackListener?.(mediaPlayback);
window.wallpaperRegisterMediaTimelineListener?.(mediaTimeline);
window.wallpaperRegisterAudioListener?.(samples=>{audioEnergy=samples.reduce((a,b)=>a+Math.abs(b),0)/Math.max(samples.length,1)});
window.wallpaperPropertyListener={applyGeneralProperties(p){if(p.fps)fps=Math.max(1,p.fps)},applyUserProperties(p){if(p.kodmodulu)pairingCode=String(p.kodmodulu.value||'').trim()}};
function draw(now){requestAnimationFrame(draw);if(now-lastFrame<1000/fps)return;lastFrame=now;ctx.clearRect(0,0,420,420);let points=[];for(let i=0;i<108;i++){let a=i*Math.PI*2/108,r=151+2*Math.sin(a*7+.7)+1.2*Math.sin(a*17)+Math.min(audioEnergy,1)*3*Math.sin(a*14-now/150);points.push([210+Math.cos(a)*r,210+Math.sin(a)*r])}ctx.beginPath();points.forEach(([x,y],i)=>i?ctx.lineTo(x,y):ctx.moveTo(x,y));ctx.closePath();ctx.fillStyle='#2d172435';ctx.fill();ctx.strokeStyle='#a0293b';ctx.lineWidth=5;ctx.stroke();ctx.strokeStyle='#2d1119';ctx.lineWidth=2.4;ctx.stroke();for(let i=0;i<112;i++){let a=i*Math.PI*2/112,r=155+2*Math.sin(a*7+.7)+1.2*Math.sin(a*17),h=3+6*Math.pow((1+Math.sin(a*5+1.2))/2,3)+Math.min(audioEnergy,1)*18;ctx.beginPath();ctx.moveTo(210+Math.cos(a)*r,210+Math.sin(a)*r);ctx.lineTo(210+Math.cos(a)*(r+h),210+Math.sin(a)*(r+h));ctx.strokeStyle='#2d1119';ctx.lineWidth=2.5;ctx.stroke()}if(!dragging&&duration>0)seek.value=Math.round(Math.min(1,(position+(playback?(now-updated)/1000:0))/duration)*1000)}
requestAnimationFrame(draw);
let clearMessage;
function notice(s){message.textContent=s;clearTimeout(clearMessage);clearMessage=setTimeout(()=>message.textContent='',3500)}
async function command(action,seconds){
 if(!/^[A-F0-9]{48}$/.test(pairingCode)){notice('Wpisz kod modułu w ustawieniach tapety');return}
 try{
  const response=await fetch('http://127.0.0.1:49173/',{method:'POST',headers:{'Content-Type':'application/json','X-Night-Route-Token':pairingCode},body:JSON.stringify({action,position:seconds||0})});
  if(response.status===409){notice('Spotify nie wykonało polecenia');return}
  if(!response.ok)throw Error('control unavailable');
 }catch{notice('Uruchom moduł i sprawdź kod')}
}
document.querySelectorAll('button').forEach(b=>b.addEventListener('click',()=>command(b.dataset.command==='toggle'?(playback?'pause':'play'):b.dataset.command)));
seek.addEventListener('pointerdown',()=>dragging=true);
seek.addEventListener('change',()=>{dragging=false;command('seek',Number(seek.value)/1000*duration)});
seek.addEventListener('pointerup',()=>dragging=false);
cover.addEventListener('click',()=>command(playback?'pause':'play'));
let ringDrag=null;
ring.addEventListener('pointerdown',e=>{let b=ring.getBoundingClientRect(),x=(e.clientX-b.left)*420/b.width-210,y=(e.clientY-b.top)*420/b.height-210,r=Math.hypot(x,y);if(r<132||r>178)return;ringDrag={angle:Math.atan2(y,x),pos:position+(playback?(performance.now()-updated)/1000:0),moved:false};ring.setPointerCapture(e.pointerId)});
ring.addEventListener('pointermove',e=>{if(!ringDrag)return;let b=ring.getBoundingClientRect(),a=Math.atan2((e.clientY-b.top)*420/b.height-210,(e.clientX-b.left)*420/b.width-210),d=Math.atan2(Math.sin(a-ringDrag.angle),Math.cos(a-ringDrag.angle));ringDrag.pos=Math.max(0,Math.min(duration,ringDrag.pos+d/Math.PI/2*30));ringDrag.angle=a;ringDrag.moved||=Math.abs(d)>.002;dragging=true;if(duration)seek.value=Math.round(ringDrag.pos/duration*1000)});
ring.addEventListener('pointerup',()=>{if(!ringDrag)return;if(ringDrag.moved)command('seek',ringDrag.pos);else command('seek',((ringDrag.angle+Math.PI/2+2*Math.PI)%(2*Math.PI))/(2*Math.PI)*duration);ringDrag=null;dragging=false});


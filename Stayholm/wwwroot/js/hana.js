(()=>{
const $=s=>document.querySelector(s),lang=document.documentElement.lang,L=(tr,en,ja)=>lang.startsWith('ja')?ja:lang.startsWith('tr')?tr:en;
const fail=L('Şu anda veri alınamadı.','Data unavailable.','現在取得できません。');
function add(parent,tag,text,href){
 const el=document.createElement(tag);el.textContent=text;if(href)el.href=href;parent.append(el);return el
}
async function get(url,options){let r=await fetch(url,options);if(!r.ok)throw Error(r.status);return r.json()}
const chat=$('.concierge');
if(chat){
 const log=chat.querySelector('.messages'),form=chat.querySelector('form'),field=form.elements.message;
 let thread=crypto.randomUUID(),busy=false;
 function reset(id){if(busy)return;thread=id||crypto.randomUUID();log.replaceChildren();field.focus()}
 chat.querySelector('[data-reset]').onclick=()=>reset();
 document.querySelectorAll('[data-thread]').forEach(b=>b.onclick=()=>{reset(b.dataset.thread);chat.scrollIntoView();add(log,'p',b.parentNode.querySelector('h3').textContent)});
 chat.querySelectorAll('.ideas button').forEach(b=>b.onclick=()=>{field.value=b.textContent;field.focus()});
 form.onsubmit=async e=>{
 e.preventDefault();if(busy||!field.value.trim())return;
 busy=true;form.ariaBusy='true';form.querySelector('button').disabled=true;let body=new FormData(form);body.set('thread',thread);
 add(log,'p',field.value).className='mine';field.value='';
 const bubble=add(log,'article',L('HANA yazıyor…','HANA is typing…','花が入力中…'));bubble.className='typing';log.scrollTop=log.scrollHeight;
 try{
 let r=await get(form.action,{method:'POST',body,signal:AbortSignal.timeout(29000)});
 bubble.textContent=[r.answer,r.plan].filter(Boolean).join('\n');
 let copy=add(bubble,'button',L('Kopyala','Copy','コピー'));
 copy.onclick=async()=>{try{await navigator.clipboard.writeText([r.answer,r.plan].join('\n'));copy.textContent='✓'}catch{copy.textContent=fail}};
 if(r.plan){
 add(bubble,'a',r.id?L('Planı düzenle / PDF','Edit plan / PDF','編集 / PDF'):L('Kaydetmek için giriş yap','Sign in to save','ログインして保存'),r.id?'/Hana?turn='+r.id+'#turn-'+r.id:'/Account/Login?returnUrl=/Hana');
 let map=add(bubble,'div','');map.dataset.wards=r.districts.join(',');installMap(map)
 }
 for(let h of r.cards){
 const card=add(bubble,'a','','/Explore/Details/'+encodeURIComponent(h.id));card.className='recommend';
 add(card,'img','').src=h.image;add(card,'strong',h.title);
 add(card,'small','¥'+h.night.toLocaleString(lang)+' / '+L('gece','night','泊')+' · '+h.capacity+' '+L('kişi','guests','名')+(h.total?' · Σ ¥'+h.total.toLocaleString(lang):''));
 add(card,'small',h.amenities.join(' · '));
 }
 }catch(err){bubble.textContent=err.message=='400'?L('Tarih ve filtreleri kontrol edin. Kişisel bilgi eklemeyin.','Check dates and filters. Exclude personal data.','条件と日程をご確認ください。個人情報は不要です。'):fail+' '+L('Rehberi açabilirsiniz.','Try the guide.','ガイドをご覧ください。')}
 finally{form.removeAttribute('aria-busy');form.querySelector('button').disabled=false;bubble.className='reply';log.scrollTop=bubble.offsetTop-log.offsetTop;busy=false}
 }
}
if($('#weather')){const weather=$('#weather');weather.classList.add('pending');get('/Kyoto/Conditions').then(({weather:w,rates,currency})=>{
 $('#weather').textContent=w?' '+w.time.replace('T',' ')+' JST · '+w.temperature+' °C · '+w.rain+' mm · '+w.wind+' km/h':fail;
 const select=$('#money');select.value=localStorage.kyoCurrency||currency||'JPY';
 function convert(){
 const rate=rates?.find(r=>r.quote===select.value);
 $('#rate').textContent=rate?' '+rate.date+' · ¥1 ≈ '+rate.rateValue+' '+rate.quote:!rates||select.value!='JPY'?fail:'';
 document.querySelectorAll('[data-yen]').forEach(el=>{el.dataset.original??=el.textContent;el.classList.remove('changed');requestAnimationFrame(()=>requestAnimationFrame(()=>el.classList.add('changed')));el.textContent=el.dataset.original+(rate?' (≈ '+new Intl.NumberFormat(lang,{style:'currency',currency:rate.quote}).format(+el.dataset.yen*rate.rateValue)+')':'')});
 }
 document.addEventListener('stays:updated',convert);select.onchange=()=>{localStorage.kyoCurrency=select.value;convert()};convert()
}).catch(()=>weather.textContent=fail).finally(()=>weather.classList.remove('pending'))}
const cal=$('.dates');
if(cal){
const [prev,next]=cal.querySelectorAll('button'),grid=cal.querySelector('div'),start=$('#CheckInDate'),end=$('#CheckOutDate');
prev.disabled=next.disabled=true;
get('/Kyoto/Calendar?id='+encodeURIComponent(cal.dataset.id)).then(({today,busy})=>{
 let offset=0,chooseEnd=false;
 function render(){
 let m=new Date(today+'T00:00:00Z');m.setUTCDate(1);m.setUTCMonth(m.getUTCMonth()+offset);
 cal.querySelector('strong').textContent=m.toLocaleDateString(lang,{month:'long',year:'numeric',timeZone:'UTC'});
 prev.disabled=offset===0;next.disabled=offset===12;grid.replaceChildren();
 for(let j=0;j<7;j++)add(grid,'small',new Date(Date.UTC(2024,0,1+j)).toLocaleDateString(lang,{weekday:'short',timeZone:'UTC'}));
 let month=m.getUTCMonth();
 for(let j=0;j<(m.getUTCDay()+6)%7;j++)add(grid,'span','');
 while(m.getUTCMonth()===month){
 const d=m.toISOString().slice(0,10),b=add(grid,'button',m.getUTCDate());
 b.type='button';b.title=d;
 b.disabled=d<today||m-new Date(today)>=365*86400000||(chooseEnd&&d>start.value?busy.some(n=>n>=start.value&&n<d)||m-start.valueAsDate>90*86400000:busy.includes(d));
 if(d===start.value||d===end.value)b.className='marked';
 b.onclick=()=>{if(!chooseEnd||d<=start.value){start.value=d;end.value='';end.min=new Date(m.getTime()+86400000).toISOString().slice(0,10);chooseEnd=true}else{end.value=d;chooseEnd=false}render()};
 m.setUTCDate(m.getUTCDate()+1);
 }
 }
 prev.onclick=()=>{offset--;render()};next.onclick=()=>{offset++;render()};render()
}).catch(()=>grid.textContent=fail)
}
let geo;
function installMap(box){
 const btn=add(box,'button',L('Haritayı aç','Open map','地図を開く')+' · OpenStreetMap');btn.type='button';
 btn.onclick=async()=>{
 try{
 const [areas,points]=await(geo??=Promise.all([get('/brand/wards.json'),get('/Kyoto/Points')]));
 const wards=(box.dataset.wards||'').split(',').filter(Boolean);
 box.replaceChildren();box.classList.add('loadedmap');
 const map=window.L.map(box,{scrollWheelZoom:false}).setView([35.01,135.76],12);
 const tiles=window.L.tileLayer('https://tile.openstreetmap.org/{z}/{x}/{y}.png',{maxZoom:19,attribution:'© <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a>'}).addTo(map);
 tiles.once('tileerror',()=>{box.title=fail;map.attributionControl.addAttribution(fail)});
 let bounds=[];
 for(const a of areas.paths.filter(a=>!wards.length||wards.includes(a.name))){
 let paths=a.path.split('Z').filter(Boolean).map(line=>line.slice(1).split(' ').map(pair=>{let [x,y]=pair.split(',').map(Number);return [35.35-y/1780,135.5+x/1450]}));
 let label=document.createElement('div');add(label,'strong',a.name+' · '+a.ja);
 for(let point of points.filter(p=>p.ward===a.name)){add(label,'p',point.name);if(point.latitude!=null&&point.longitude!=null)window.L.marker([point.latitude,point.longitude]).bindTooltip(add(document.createElement('div'),'span',point.name)).addTo(map)}
 const polygon=window.L.polygon(paths,{color:'#792d42',weight:1,fillOpacity:.15}).addTo(map).bindPopup(label);
 if(wards.length){bounds.push(polygon.getBounds());polygon.bindTooltip(String(wards.indexOf(a.name)+1)+' · '+a.name,{permanent:true})}
 }
 if(bounds.length){let b=bounds[0];bounds.forEach(x=>b.extend(x));map.fitBounds(b,{padding:[15,15]})}
 }catch{box.textContent=fail;geo=null}
 }
}
document.querySelectorAll('.kyomap').forEach(installMap)
})();


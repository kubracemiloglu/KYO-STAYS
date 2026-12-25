(()=>{
'use strict';
const $=s=>document.querySelector(s),all=(s,scope=document)=>[...scope.querySelectorAll(s)];
const reduced=matchMedia('(prefers-reduced-motion: reduce)'),small=matchMedia('(max-width:760px)');
const ease='cubic-bezier(.21,.74,.24,1)';
const active=new Set();
function play(el,frames,duration=420,delay=0){
 if(!el?.animate||reduced.matches)return;
 const anim=el.animate(frames,{duration,delay,easing:ease,fill:'backwards'});
 active.add(anim);anim.oncancel=anim.onfinish=()=>active.delete(anim);return anim;
}
const lang=document.documentElement.lang.slice(0,2);
const label=(tr,en,ja)=>lang==='tr'?tr:lang==='ja'?ja:en;
const scene=$('.scene');
if(scene){
 const month=Number(new Intl.DateTimeFormat('en',{timeZone:'Asia/Tokyo',month:'numeric'}).format(new Date()));
 scene.dataset.season=['winter','spring','summer','autumn'][Math.floor(month%12/3)];
 const petals=document.createElement('div');petals.className='veil';petals.ariaHidden='true';scene.append(petals);
 if(!reduced.matches)for(let i=0;i<(small.matches?3:9);i++){
  const petal=document.createElement('i');
  petal.style.cssText='--x:'+(5+i*33%91)+'%;--delay:'+(-i*.31)+'s;--duration:'+(4.6+i%3*.18)+'s';
  petals.append(petal);
 }
 const mast=$('.mast'),copy=$('.intro'),seal=$('.kanji');
 let queued=false;
 function update(){
  queued=false;
  const y=Math.max(0,scrollY),height=scene.offsetHeight;
  mast.classList.toggle('past',y>height-68);
  const offset=small.matches||reduced.matches?0:Math.min(y,height);
  copy.style.transform='translateY('+offset*.065+'px)';
  seal.style.transform='translateY('+offset*.13+'px)';
  petals.style.transform='translateY('+offset*.19+'px)';
 }
 update();addEventListener('scroll',()=>{if(!queued){queued=true;requestAnimationFrame(update)}},{passive:true});
 reduced.addEventListener('change',update);small.addEventListener('change',update);
}
function watch(scope){
 for(const img of all('.house-grid img,.house-gallery img',scope)){
  function ready(){
   img.classList.remove('waiting');
   if(img.naturalWidth)play(img,[{clipPath:'inset(0 0 65% 0)',opacity:.35},{clipPath:'inset(0)',opacity:1}],small.matches?290:650);
  }
  if(!img.complete){img.classList.add('waiting');img.addEventListener('load',ready,{once:true});img.addEventListener('error',ready,{once:true})}
 }
 if(!('IntersectionObserver' in window)||reduced.matches)return;
 const observer=new IntersectionObserver(entries=>{
  let order=0;
  for(const e of entries)if(e.isIntersecting){
   observer.unobserve(e.target);
   play(e.target,[{opacity:.15,transform:'translateY(20px)'},{opacity:1,transform:'translateY(0)'}],small.matches?290:520,Math.min(4,order++)*(small.matches?30:70));
  }
 },{rootMargin:'0px 0px -3% 0px'});
 all('.house-grid article,.review,.collection>h2,.feature,.hanalink,.metric-grid article,.charts article,.member-nav',scope).forEach(el=>observer.observe(el));
}
watch(document);
const gallery=$('dialog.photo');
if(gallery){
 const image=gallery.querySelector('img');
 image.tabIndex=0;image.setAttribute('role','button');image.setAttribute('aria-label',label('Yakınlaştır','Zoom','拡大'));
 image.onclick=e=>{
  image.style.transformOrigin=e.detail?((e.clientX-image.getBoundingClientRect().left)/image.clientWidth*100)+'% '+((e.clientY-image.getBoundingClientRect().top)/image.clientHeight*100)+'%':'center';
  image.classList.toggle('zoom');
 };
 image.onkeydown=e=>{if(e.key==='Enter'||e.key===' '){e.preventDefault();image.click()}};
 gallery.addEventListener('close',()=>image.classList.remove('zoom'));
 image.addEventListener('load',()=>{image.classList.remove('zoom');play(image,[{opacity:.3,transform:'scale(.97)'},{opacity:1,transform:'scale(1)'}],310)});
}
const filters=$('.Explore-Index .filter-row');
if(filters){
 const opener=$('.phase-panel>.filters'),closer=filters.querySelector('.filters');
 filters.id='stay-filters';opener.setAttribute('aria-controls',filters.id);opener.ariaExpanded='false';
 opener.addEventListener('click',()=>{opener.ariaExpanded='true';closer.focus({preventScroll:true})});
 closer.addEventListener('click',()=>{opener.ariaExpanded='false';opener.focus({preventScroll:true})});
 // A complete GET remains the fallback. Keep the map and its event handlers intact.
 if(window.fetch&&window.AbortController){
  let current;
  filters.addEventListener('submit',async e=>{
   e.preventDefault();current?.abort();const request=current=new AbortController();
   const url=new URL(location.pathname,location.origin);url.search=new URLSearchParams(new FormData(filters));
   if(filters.classList.contains('active'))closer.click();
   const grid=$('.house-grid'),summary=$('#wards + p'),timer=setTimeout(()=>request.abort(),12000);
   grid.ariaBusy='true';grid.classList.add('loading');
   grid.replaceChildren(...Array.from({length:3},()=>document.createElement('article')));
   if(summary){summary.setAttribute('role','status');summary.textContent=label('Aranıyor…','Searching…','検索中…')}
   try{
    const r=await fetch(url,{signal:request.signal});
    if(!r.ok||r.redirected)throw Error();
    const doc=new DOMParser().parseFromString(await r.text(),'text/html');
    if(current!==request)return;
    const fresh=doc.querySelector('.house-grid');
    if(!fresh)throw Error();
    const errors=filters.querySelector('[data-valmsg-summary]');
    if(errors)errors.replaceWith(doc.querySelector('.filter-row [data-valmsg-summary]'));
    if(summary)summary.replaceWith(doc.querySelector('#wards + p'));
    grid.nextElementSibling?.matches('p')&&grid.nextElementSibling.remove();
    grid.nextElementSibling?.replaceWith(doc.querySelector('.phase-panel>nav'));
    if(fresh.nextElementSibling?.matches('p'))grid.after(fresh.nextElementSibling);
    grid.replaceWith(fresh);watch(fresh);document.dispatchEvent(new Event('stays:updated'));
    history.replaceState(null,'',url);
    const status=$('#wards + p');
    if(status)status.setAttribute('role','status');
    if(!$('.validation-summary-errors'))(status||fresh).scrollIntoView({block:'start'});
   }catch{if(current===request)location.assign(url)}
   finally{clearTimeout(timer)}
  });
 }
}
document.addEventListener('keydown',e=>{
 if(e.key!=='Escape'||$('dialog[open]'))return;
 if($('#menu.open'))$('#toggle').click();
 if(filters?.classList.contains('active'))filters.querySelector('.filters').click();
});
for(const form of all('.booking-form,.Explore-BookingSummary form[action*="Confirm"],.finder,form[action*="Favorite"]')){
 const note=document.createElement('span');note.className='request-note';note.setAttribute('role','status');form.append(note);
 form.addEventListener('submit',e=>{
  if(form.ariaBusy==='true'){e.preventDefault();return}
  if(e.defaultPrevented)return;
  form.ariaBusy='true';
  note.textContent=form.matches('.booking-form')?label('Müsaitlik kontrol ediliyor…','Checking availability…','空室を確認中…'):label('İşleniyor…','Processing…','処理中…');
  // Keep the submitter enabled so its name/value reaches MVC.
 });
 addEventListener('pageshow',()=>{form.removeAttribute('aria-busy');note.textContent=''});
}
const counters=all('.admin .metric-grid strong');
let frame;
function finish(){cancelAnimationFrame(frame);for(const el of counters)el.textContent=el.dataset.final}
if(counters.length&&!reduced.matches){
 const digits=new Intl.NumberFormat(document.documentElement.lang).formatToParts(1.1).find(p=>p.type==='decimal').value;
 const values=counters.map(el=>{
  const final=el.dataset.final=el.textContent;
  el.setAttribute('aria-label',final);
  const match=final.match(/[0-9][0-9.,]*/);
  if(!match)return null;
  const decimals=match[0].split(digits)[1]?.length||0;
  return {el,final,raw:match[0],value:Number(match[0].replace(/\D/g,''))/10**decimals,fmt:new Intl.NumberFormat(document.documentElement.lang,{minimumFractionDigits:decimals,maximumFractionDigits:decimals})};
 });
 const start=performance.now();
 function tick(now){
  const t=Math.min(1,Math.max(0,(now-start)/780));
  if(t===1||reduced.matches){finish();return}
  for(const x of values)if(x)x.el.textContent=x.final.replace(x.raw,x.fmt.format(x.value*(1-(1-t)**3)));
  frame=requestAnimationFrame(tick);
 }
 frame=requestAnimationFrame(tick);
}
reduced.addEventListener('change',()=>{
 if(reduced.matches){active.forEach(a=>a.cancel());if(counters[0]?.dataset.final)finish();
 for(const chart of Object.values(window.Chart?.instances||{})){chart.stop();chart.update('none')}
 }
});
})();

for(const article of document.querySelectorAll('.charts article')){
 const canvas=article.querySelector('canvas'),heading=article.querySelector('h2');
 if(!canvas||!window.Chart?.getChart(canvas))continue;
 const expand=document.createElement('button'),dialog=document.createElement('dialog'),close=document.createElement('button');
 expand.type=close.type='button';expand.className='expand-chart';expand.textContent='⤢';close.textContent='×';
 const lang=document.documentElement.lang.slice(0,2);
 expand.setAttribute('aria-label',({tr:'Büyüt',ja:'拡大'}[lang]||'Expand')+' · '+heading.textContent);
 close.setAttribute('aria-label',({tr:'Kapat',ja:'閉じる'}[lang]||'Close'));
 dialog.className='chart-dialog';dialog.setAttribute('aria-label',heading.textContent);
 dialog.append(close,heading.cloneNode(true));article.prepend(expand);document.querySelector('#admin').append(dialog);
 const wrap=canvas.parentNode;
 expand.onclick=()=>{dialog.append(wrap);dialog.showModal();Chart.getChart(canvas).resize()};
 close.onclick=()=>dialog.close();
 dialog.onclose=()=>{article.append(wrap);Chart.getChart(canvas).resize();expand.focus()};
}

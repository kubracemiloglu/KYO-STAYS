(()=>{
const $=s=>document.querySelector(s),all=s=>[...document.querySelectorAll(s)],root=document.documentElement;
root.classList.add('js');
$('#culture')?.addEventListener('change',e=>e.target.form.requestSubmit());
$('#toggle')?.addEventListener('click',e=>e.currentTarget.setAttribute('aria-expanded',$('#menu').classList.toggle('open')));
const guide=$('.guide'),menu=$('#menu'),toggle=$('#toggle');
if(guide){
 document.addEventListener('click',e=>{if(!guide.contains(e.target))guide.open=false});
 document.addEventListener('focusin',e=>{if(!guide.contains(e.target))guide.open=false});
 document.addEventListener('keydown',e=>{
  if(e.key!=='Escape'||document.querySelector('dialog[open]'))return;
  if(guide.open){guide.open=false;guide.querySelector('summary').focus()}
  else if(menu.classList.contains('open')){toggle.click();toggle.focus()}
 });
 all('#menu a').forEach(a=>{if(a.pathname===location.pathname&&a.search===location.search)a.setAttribute('aria-current','page')});
}
all('.member-nav a').forEach(a=>{if(a.pathname===location.pathname)a.setAttribute('aria-current','page')});
all('[data-open]').forEach(b=>b.onclick=()=>document.getElementById(b.dataset.open).showModal());
all('[data-close]').forEach(b=>b.onclick=()=>b.closest('dialog').close());
let slide=0,revision=0;
all('.scene [data-step]').forEach(b=>b.onclick=async()=>{
 const serial=++revision,old=$('.scene .back'),incoming=new Image();
 slide=(slide+Number(b.dataset.step)+3)%3;
 incoming.className='back';incoming.alt=old.alt;incoming.src='/brand/'+slide+'.webp';
 try{await incoming.decode()}catch{if(serial===revision)slide=Number($('#number').textContent)-1;return}
 if(serial!==revision)return;
 all('.scene .leaving').forEach(el=>el.remove());
 old.classList.add('leaving');old.removeAttribute('alt');old.ariaHidden='true';old.after(incoming);
 $('#number').textContent='0'+(slide+1);
 if(!incoming.animate||matchMedia('(prefers-reduced-motion: reduce)').matches){old.remove();return}
 const fade=incoming.animate([{opacity:0},{opacity:1}],{duration:matchMedia('(max-width:760px)').matches?360:780,easing:'ease-in-out'});
 const preference=matchMedia('(prefers-reduced-motion:reduce)');const stop=()=>fade.finish();preference.addEventListener('change',stop);fade.onfinish=fade.oncancel=()=>{preference.removeEventListener('change',stop);old.remove()};
});
all('.filters').forEach(b=>b.onclick=()=>$('.filter-row').classList.toggle('active'));
for(const form of all('.finder,.booking-form,.Explore-Index .filter-row')){
 const [start,end]=form.querySelectorAll('input[type=date]');
 if(start&&end)start.onchange=()=>{if(start.value){end.min=new Date(start.valueAsNumber+86400000).toISOString().slice(0,10);if(end.value<end.min)end.value=end.min;end.required=true}else{end.removeAttribute('min');end.required=start.required}};
}
const gallery=$('.house-gallery');
if(gallery){
 const pics=all('.house-gallery img'),d=document.createElement('dialog');
 d.className='photo';d.innerHTML='<button aria-label="Close">×</button><button aria-label="Previous">←</button><img alt=""><button aria-label="Next">→</button>';document.body.append(d);
 let pos=0,x=0;const [close,prev,next]=d.querySelectorAll('button');close.dataset.close='';close.onclick=()=>d.close();
 function show(n){pos=(n+pics.length)%pics.length;d.querySelector('img').classList.remove('zoom');d.querySelector('img').src=pics[pos].src;d.querySelector('img').alt=pics[pos].alt;if(!d.open)d.showModal()}
 prev.onclick=()=>show(pos-1);next.onclick=()=>show(pos+1);
 d.onkeydown=e=>{if(e.key==='ArrowRight')next.click();if(e.key==='ArrowLeft')prev.click()};
 d.ontouchstart=e=>x=e.touches[0].clientX;d.ontouchend=e=>{let dx=x-e.changedTouches[0].clientX;if(Math.abs(dx)>40)show(pos+Math.sign(dx))};
 pics.forEach((p,i)=>{p.tabIndex=0;p.setAttribute('role','button');p.onclick=()=>show(i);p.onkeydown=e=>{if(e.key==='Enter')show(i)}});
 const bar=$('.booknow');new IntersectionObserver(([entry])=>bar.hidden=entry.isIntersecting).observe($('#book'));
}
if($('#theme')){
 const button=$('#theme');let charts=[];
 function paint(dark){
 root.classList.toggle('dark',dark);button.textContent=dark?'☀':'☾';
 if(!$('#months')||!window.Chart)return;
 const palette=getComputedStyle($('#admin')),tone=k=>palette.getPropertyValue('--'+k).trim();button.setAttribute('aria-pressed',String(dark));charts.forEach(c=>c.destroy());Chart.defaults.color=dark?'#ecd7df':'#654851';Chart.defaults.font.family='Ink';
 const m=$('#months'),a=JSON.parse(m.dataset.values),b=JSON.parse($('#states').dataset.values);
 const animation=matchMedia('(prefers-reduced-motion:reduce)').matches?false:{duration:matchMedia('(max-width:760px)').matches?360:850,easing:'easeOutQuart'};
 charts=[new Chart(m,{type:'bar',data:{labels:a.map(x=>x.month),datasets:[{label:m.dataset.label,data:a.map(x=>x.count),backgroundColor:tone('chart'),borderRadius:3,maxBarThickness:42}]},options:{animation,maintainAspectRatio:false,plugins:{legend:{display:false}},scales:{y:{beginAtZero:true,ticks:{precision:0}},x:{grid:{display:false}}}}}),
 new Chart($('#states'),{type:'doughnut',data:{labels:b.map(x=>x.label),datasets:[{data:b.map(x=>x.count),backgroundColor:[tone('chart'),tone('rose'),tone('mint'),tone('sand')],borderWidth:0,spacing:3}]},options:{animation,cutout:'72%',maintainAspectRatio:false,plugins:{legend:{position:'bottom'}}}})];
 }
 paint(localStorage.kyoTheme==='dark');button.onclick=()=>{let dark=!root.classList.contains('dark');localStorage.kyoTheme=dark?'dark':'light';paint(dark);window.adminToast?.((document.documentElement.lang.startsWith('tr')?['Açık tema','Koyu tema']:document.documentElement.lang.startsWith('ja')?['ライトモード','ダークモード']:['Light mode','Dark mode'])[Number(dark)])}
}
})();

if(document.querySelector('#wards')){
 const svg=document.querySelector('.atlas svg'),nav=document.querySelector('.atlas nav');
 fetch('/brand/wards.json').then(r=>r.json()).then(({box,paths})=>{
 svg.setAttribute('viewBox',box.join(' '));
 for(const {name,ja,path} of paths){
 const a=document.createElementNS(svg.namespaceURI,'a'),shape=document.createElementNS(svg.namespaceURI,'path'),link=document.createElement('a');
 const url=new URL('/Explore',location.origin);
 if(location.pathname.startsWith('/Explore'))url.search=new URLSearchParams(new FormData(document.querySelector('.Explore-Index .filter-row')));
 url.searchParams.set('District',name);
 link.href=url;link.textContent=document.documentElement.lang.startsWith('ja')?ja:name;
 a.setAttribute('href',url);
 for(const target of [a,link])target.addEventListener('click',()=>{if(location.pathname.startsWith('/Explore')){url.search=new URLSearchParams(new FormData(document.querySelector('.Explore-Index .filter-row')));url.searchParams.set('District',name);a.setAttribute('href',url);link.href=url}});a.setAttribute('aria-label',link.textContent);
 shape.setAttribute('d',path);a.append(shape);svg.append(a);nav.append(link);
 for(const el of [a,link]){el.onfocus=el.onmouseenter=()=>{a.classList.add('lit');link.classList.add('lit')};el.onblur=el.onmouseleave=()=>{a.classList.remove('lit');link.classList.remove('lit')}}
 }
 }).catch(()=>document.querySelector('[data-open=wards]').hidden=true)
}


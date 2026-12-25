(() => {
"use strict";
const search=document.getElementById("tableSearch"),status=document.getElementById("statusFilter"),rating=document.getElementById("ratingFilter");
const rows=Array.from(document.querySelectorAll("[data-row]")),cards=Array.from(document.querySelectorAll("[data-card]"));
function apply(){const q=(search?.value||"").toLocaleLowerCase();[...rows,...cards].forEach(row=>{row.hidden=!(row.textContent.toLocaleLowerCase().includes(q)&&(!status?.value||row.dataset.status===status.value)&&(!rating?.value||row.dataset.rating===rating.value));});}
[search,status,rating].forEach(e=>e?.addEventListener("input",apply));
document.getElementById("sortRows")?.addEventListener("change",e=>{const sign=e.target.value==="desc"?-1:1;rows.sort((a,b)=>sign*(a.dataset.name||"").localeCompare(b.dataset.name||"")).forEach(r=>r.parentNode.appendChild(r));});
document.querySelectorAll("[data-view]").forEach(button=>button.addEventListener("click",()=>{document.getElementById("tableView").hidden=button.dataset.view!=="table";document.getElementById("cardsView").hidden=button.dataset.view!=="cards";}));
document.getElementById("exportRows")?.addEventListener("click",()=>{
const safe=value=>{let v=String(value||"").trim();if(/^[=+\-@\t\r]/.test(v))v="'"+v;return '"'+v.replaceAll('"','""')+'"';};
const table=document.getElementById("dataTable");if(!table)return;
const csv=Array.from(table.rows).filter(r=>!r.hidden).map(r=>Array.from(r.cells).slice(0,-1).map(c=>safe(c.textContent)).join(";")).join("\r\n");
const url=URL.createObjectURL(new Blob(["\uFEFF"+csv],{type:"text/csv;charset=utf-8"}));const link=document.createElement("a");link.href=url;link.download="kyo-stays.csv";link.click();setTimeout(()=>URL.revokeObjectURL(url),500);
});
})();


(() => {
"use strict";
const form=document.getElementById("reservationForm");if(!form)return;
const output=document.getElementById("quote");let controller;
async function quote(){
controller?.abort();controller=new AbortController();
const params=new URLSearchParams();["HouseId","CheckInDate","CheckOutDate","GuestCount"].forEach(name=>params.set(name,form.elements[name].value));
try{const response=await fetch("/Reservation/Quote?"+params,{signal:controller.signal,headers:{"Accept":"application/json"}});const result=await response.json();output.textContent=result.message;}catch(error){if(error.name!=="AbortError")output.textContent=form.dataset.fallback||"";}
}
form.addEventListener("change",quote);
document.querySelectorAll("[data-step]").forEach(button=>button.addEventListener("click",()=>{const el=form.elements.GuestCount;el.value=Math.max(1,Math.min(50,Number(el.value)+Number(button.dataset.step)));quote();}));
form.addEventListener("submit",event=>{const start=form.elements.CheckInDate,end=form.elements.CheckOutDate;if(end.value<=start.value){end.setCustomValidity(form.dataset.dateError||"Invalid dates");end.reportValidity();event.preventDefault();}else end.setCustomValidity("");});
form.elements.CheckOutDate.addEventListener("input",()=>form.elements.CheckOutDate.setCustomValidity(""));
quote();
})();


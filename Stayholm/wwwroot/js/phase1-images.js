document.addEventListener("error",event=>{if(event.target instanceof HTMLImageElement && !event.target.src.endsWith("/images/house-placeholder.svg"))event.target.src="/images/house-placeholder.svg";},true);


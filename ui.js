"use strict";

// Long collections keep their controls on screen and expose every item by page.
function paginateItems(container, pageSize){
  if(container.nextElementSibling?.classList.contains("pagination"))container.nextElementSibling.remove();
  const items=Array.from(container.children);
  if(!items.length)return;
  const navigation=document.createElement("nav");
  navigation.className="pagination";
  navigation.setAttribute("aria-label","List pages");
  let page=0;
  function render(){
    const pages=Math.ceil(items.length/pageSize);
    items.forEach((item,i)=>item.hidden=Math.floor(i/pageSize)!==page);
    navigation.hidden=pages===1;
    navigation.innerHTML='<button type="button" aria-label="Previous page"'+(page===0?" disabled":"")+'>← Previous</button>'+
      '<span aria-live="polite">'+(page+1)+' / '+pages+'</span>'+
      '<button type="button" aria-label="Next page"'+(page===pages-1?" disabled":"")+'>Next →</button>';
    const buttons=navigation.querySelectorAll("button");
    buttons[0].onclick=()=>{page--;render();navigation.querySelector("button:not(:disabled)")?.focus();};
    buttons[1].onclick=()=>{page++;render();navigation.querySelector("button:not(:disabled)")?.focus();};
  }
  container.after(navigation);
  render();
}

let layoutResize;
window.addEventListener("resize",()=>{
  clearTimeout(layoutResize);
  layoutResize=setTimeout(()=>{
    prepareLayout(document.querySelector("main"));
    const dialog=document.querySelector("dialog[open]");
    if(dialog)prepareLayout(dialog);
  },100);
});

function prepareLayout(root){
  const compact=window.innerWidth<700||window.innerHeight<560;
  root.querySelectorAll(".choices").forEach(el=>paginateItems(el,compact?2:3));
  root.querySelectorAll(".store-grid").forEach(el=>paginateItems(el,window.innerHeight<560?1:window.innerWidth<1000?2:4));
  root.querySelectorAll(".roster").forEach(el=>paginateItems(el,window.innerWidth<1000||window.innerHeight<700?1:3));
  root.querySelectorAll(".guide-entries").forEach(el=>paginateItems(el,1));
  root.querySelectorAll(".card-list").forEach(el=>paginateItems(el,compact?1:3));
  root.querySelectorAll(".booking-offers").forEach(el=>paginateItems(el,compact?2:3));
}

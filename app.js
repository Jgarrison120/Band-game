"use strict";
const main=document.querySelector("#main"),modal=document.querySelector("#modal"),dialogBody=document.querySelector("#dialog-body");
const SAVE="last-exit-tour-v1",PREF="last-exit-settings-v1";
const escapeHtml=s=>String(s).replace(/[&<>"']/g,c=>({"&":"&amp;","<":"&lt;",">":"&gt;",'"':"&quot;","'":"&#39;"})[c]);
const shapes={
  sound:'<path d="M3 9h4l5-4v14l-5-4H3zM16 8q5 4 0 8m3-11q8 7 0 14"/>',
  mute:'<path d="M3 9h4l5-4v14l-5-4H3zM16 9l6 6m0-6-6 6"/>',
  settings:'<path d="m9.5 3 .6-1h3.8l.6 2 2 .9 2-.5 2 3.2-1.4 1.5.2 2.4 1.4 1.6-1.9 3.4-2-.4-2 1.2-.6 2.1h-4l-.6-2.1-2-1.2-2 .4-1.9-3.4 1.4-1.6.2-2.4-1.4-1.5 2-3.2 2 .5 2-.9z" transform="translate(0 1)"/><circle cx="12" cy="12" r="3"/>',
  road:'<path d="m3 21 5-18m8 0 5 18M12 4v3m0 4v3m0 4v3"/>',
  route:'<path d="m2 5 6-2 8 3 6-2v15l-6 2-8-3-6 2zM8 3v15m8-12v15"/><path d="m5 12 5-3 4 4 5-5" stroke-dasharray="2 2"/>',
  amp:'<rect x="3" y="6" width="18" height="15" rx="1"/><path d="M8 6V3h8v3M3 11h18m-14 4h10m-10 3h10"/><circle cx="7" cy="8.5" r=".4"/><circle cx="10" cy="8.5" r=".4"/>',
  ticket:'<path d="m3 8 16-5 2 6q-3 1-2 3t3 1l1 4-17 5-1-4q3-1 2-3t-3-1zM14 7l3 10" />',
  arrow:'<path d="M4 12h15m-5-6 6 6-6 6"/>',external:'<path d="M5 19 19 5M7 5h12v12"/>',
  back:'<path d="M20 12H4m6 6-6-6 6-6"/>',play:'<path d="M6 3v18l15-9z" fill="currentColor" stroke="none"/>',
  tape:'<rect x="2" y="5" width="20" height="15" rx="1"/><rect x="5" y="8" width="14" height="5" rx="2.5"/><path d="m6 20 2-4h8l2 4"/>',
  crew:'<circle cx="9" cy="8" r="3"/><path d="M3 20v-2a6 6 0 0 1 12 0v2m1-14q6 2 1 6m1 2q4 1 4 6"/>',
  cash:'<rect x="2" y="5" width="20" height="14" rx="1"/><circle cx="12" cy="12" r="3"/><path d="M5 12h1m12 0h1"/>',
  flag:'<path d="M4 22V3q4-3 9 0t8-1v11q-3 3-8 0t-9 0"/>',
  book:'<path d="M3 5q5-2 9 1 4-3 9-1v15q-5-2-9 0-4-2-9 0zM12 6v14"/>',save:'<path d="M3 3h15l3 3v15H3zM7 3v6h10V3M7 21v-8h10v8"/>',
  van:'<path d="M2 7h13l6 5v6h-2m-4 0H8m-4 0H2zM12 7v6h8"/><circle cx="6" cy="18" r="2"/><circle cx="17" cy="18" r="2"/>'
};
const ic=(name)=>'<svg class="ico" aria-hidden="true" viewBox="0 0 24 24">'+(shapes[name]||"")+'</svg>';
const btn=(action,label,kind="secondary",extra="",disabled=false)=>'<button class="'+kind+'" data-action="'+action+'" '+extra+(disabled?" disabled":"")+'>'+label+'</button>';
function getStored(k){try{return JSON.parse(localStorage.getItem(k));}catch{return null;}}
let settings=Object.assign({sound:true,volume:75,motion:true},getStored(PREF)||{});
let run=getStored(SAVE),view="menu",draft=null,live=null,travelTimer=null,toastTimer,practiceTrack=null;
if(!run||run.version!==1||!COUNTRIES[run.country]||!VEHICLES[run.vehicle]||!Array.isArray(run.nodes)||!run.nodes[run.pos]||!Array.isArray(run.crew))run=null;
if(run)restoreGenres(run);
function save(){try{localStorage.setItem(SAVE,JSON.stringify(run));document.querySelector("#save-status").textContent="CHECKPOINT SAVED";}catch{document.querySelector("#save-status").textContent="SAVE UNAVAILABLE";toast("Browser storage is unavailable. This run lasts for this session.");}}
function prefs(){try{localStorage.setItem(PREF,JSON.stringify(settings));}catch{}soundUI();}
function soundUI(){const b=document.querySelector("#sound");b.innerHTML=ic(settings.sound?"sound":"mute")+"<span>SOUND "+(settings.sound?"ON":"OFF")+"</span>";b.setAttribute("aria-pressed",settings.sound);if(live){live.audio.muted=!settings.sound;live.audio.volume=settings.volume/100;}document.body.classList.toggle("still",!settings.motion);}
function toast(msg){const el=document.querySelector("#toast");el.textContent=msg;el.classList.add("active");clearTimeout(toastTimer);toastTimer=setTimeout(()=>el.classList.remove("active"),3000);}
function line(a,b){return '<div class="section-line"><span class="eyebrow"><b class="slashes">//</b>'+a+'</span><span class="section-index">'+b+'</span></div>';}
function screen(name,html){main.querySelectorAll("audio").forEach(a=>a.pause());view=name;main.dataset.view=name;main.innerHTML='<div class="screen-content">'+html+'</div>';prepareLayout(main);}
function dialog(title,body){dialogBody.querySelectorAll("audio").forEach(a=>a.pause());dialogBody.innerHTML='<div class="modal-head"><h2 id="dialog-title">'+title+'</h2><button class="close" data-action="close" aria-label="Close dialog">×</button></div>'+body;prepareLayout(dialogBody);if(!modal.open)modal.showModal();}

function menu(){
  const active=run&&!["won","lost"].includes(run.phase);
  screen("menu",line("TOUR HQ","MAIN MENU")+
    '<section class="hero"><div class="hero-copy"><span class="micro">'+(active?"CHECKPOINT / "+escapeHtml(current(run).city):"NO ACTIVE TOUR")+'</span><h1><img src="assets/wordmark.png" alt="Last Exit"></h1><div class="ribbon">BAND TOUR ROGUELIKE</div><p>One van. A country to cross. A headliner slot to earn.<br>Play the shows. Pay for gas. Keep the band together.</p><div class="actions">'+btn("new",ic("play")+"New tour","primary")+btn("continue",ic("save")+"Continue","secondary","",!active)+'</div></div><span class="caption">TOUR VAN / 19 MPG</span></section>'+
    '<div class="hero-rail"><span>'+ic("crew")+'2–3 starting members</span><span>'+ic("cash")+'$350 tour fund</span><span>'+ic("route")+'Randomized routes</span></div>'+
    '<section class="handbook"><div class="desk-head"><h2>'+ic("book")+'Tour handbook</h2></div><div class="cards">'+[
      ["route","The route","Plan your stops and keep the wheels turning.","route"],
      ["amp","Band & gear","Meet your crew and see what fits in the van.","gear"],
      ["ticket","Playing shows","Learn the rhythm controls and show cards.","shows"]
    ].map(([icon,title,desc,page])=>'<button class="desk-card" data-action="guide" data-id="'+page+'"><span class="desk-top"><span class="icon-tile">'+ic(icon)+'</span>'+ic("external")+'</span><h3>'+title+'</h3><p>'+desc+'</p></button>').join("")+'</div></section>');
}
const guideEntries={
  route:[["Choose a country","Cross the United States or Canada. Orange routes lead to the stops you can reach next. Each drive spends cash and stamina. The vehicle’s mileage sets your fuel bill."],["Read the map","♪ Live shows pay the bills. $ Shops offer supplies and upgrades. ? Stops reveal an event with a choice. ★ Marks the final venue."],["Keep a checkpoint","Your browser saves at stops and on either side of events. Leaving during a drive returns to your departure point. Leaving a show returns to soundcheck."],["Finish the tour","Meet the booking’s cash, local fan and lineup or gear requirements before driving to the finale. Warm-up shows at the booking desk can close a shortfall. Win the finale to collect the bonus, then end the tour or book another country in Forever mode."]],
  gear:[["Build a lineup","Normal starts with two random musicians and an open seat. Starter gives you three musicians sharing one genre. Seat conversions and roadside benches raise the limit to six. Pick up players on the road and decide whether to pay their hometown bonus."],["Know your crew","Talent widens the hit window. Stamina helps the band bring the crowd in on hits. Charisma improves your cut of the door. A failed set can cost a bandmate."],["Lineup bonuses","Everyone sharing a learned style gets In Sync and +10 starting crowd. An even split between two primary genres gets Genre Bender and +0.6 crowd per hit."],["Local music scenes","Music lessons add a style to a musician. All learned perks and drawbacks apply once per style. Open a member’s styles to see them."],["Collect songs","Each new musician brings one song in their original genre. Song sheets from ? events and music stores stay in your setlist, even after a musician leaves. Songs use no trunk space. At soundcheck, choose a learned song and check the venue’s likes for better pay and fan gains."],["Pack the trunk","Tires fix flats. Gas vouchers reduce your next fare. Use coffee and trail mix in Band & gear to restore stamina. The gas station, music store and Walmart stock different items."]],
  shows:[["Play the beat","Each bandmate gets one lane. Match the letter keys from left to right along the home row. With a drummer, use Space for the drum lane. Aim the center of the note at the gold perfect band. The wider green area also counts as a hit. On touchscreens, tap the lane. An early or late hit costs crowd energy."],["Work the crowd","Regular shows require 35% crowd and 30% of the notes. Headliner contracts set their own finale targets. Successful shows bring cash and fans. Hecklers punish misses. A sprained knee narrows the timing window."],["Play a card","Press 1–3 or tap a card. Power ballad lifts the crowd instantly. Find more cards in music stores. Each card refreshes for the next show."]]
};
function guide(tab){
  const tabs=[["route","The route"],["gear","Band & gear"],["shows","Playing shows"]];
  dialog("Tour handbook",'<div class="tabs">'+tabs.map(([id,t])=>btn("guide",t,id===tab?"active":"","data-id="+id)).join("")+'</div><div class="guide-entries">'+guideEntries[tab].map(([t,d])=>'<div class="entry"><strong>'+t+'</strong><p>'+d+'</p></div>').join("")+'</div>'+(tab==="shows"?'<div class="soundcheck actions">'+btn("practice-tracks","Choose practice track")+btn("practice",ic("play")+"Play a practice set","primary")+'</div>':""));

}
function portrait(m){
  const index=musicianIndex(m);
  return `<span aria-hidden="true" class="portrait" style="background-image:url('assets/portraits/${m.genre}.jpg');background-position:${(index%4)*100/3}% ${Math.floor(index/4)*100}%"></span>`;
}
function showTrack(practice=false){
  const choices=selectableTracks(practice),stored=practice?practiceTrack:run?.showTrack;
  return choices.find(t=>t.id===stored)||(practice?choices[0]:tourTrack(run));
}
function selectableTracks(practice=false){
  return practice&&(!run||["won","lost"].includes(run.phase))?TRACKS:ownedTracks(run);
}
function trackPicker(practice=false){
  const selected=showTrack(practice),choices=selectableTracks(practice);
  const options=GENRE_IDS.map(g=>'<optgroup label="'+GENRES[g].name+'">'+
    choices.filter(t=>t.genre===g).map(t=>'<option value="'+t.id+'"'+(t.id===selected.id?" selected":"")+'>'+
      t.title+' · '+Math.round(t.bpm)+' BPM</option>').join("")+'</optgroup>').join("");
  return `<div class="track-picker"><label class="field">Choose song<select data-track="${practice?"practice":"show"}">${options}</select></label>
    <audio controls preload="none" src="${selected.file}" aria-label="Preview ${selected.title}"></audio></div>`;
}
function lineupBonus(band){
  const bonus=chemistry(band);
  return `<div class="lineup-bonus"><strong>${bonus.name}</strong> <span>${bonus.detail}</span></div>`;
}
function musicianCard(m){
  const genre=GENRES[m.genre];
  const home=m.home!=null?'<small>Home · '+escapeHtml(run.nodes[m.home].city)+'</small>':"";
  return `<article class="member">
    ${portrait(m)}<div class="member-details"><span class="label">${genre.name} · ${btn("styles",stylesOf(m).length+" style"+(stylesOf(m).length===1?"":"s"),"style-link",'data-id="'+escapeHtml(m.name)+'"')}</span>
    <strong>${escapeHtml(m.name)}</strong><small>${escapeHtml(m.role)}</small>
    <span class="stat">Talent <b>${m.talent}/5</b></span>
    <span class="stat">Stamina <b>${m.stamina}/${m.maxStamina}</b></span>
    <span class="stat">Charisma <b>${m.charisma}/5</b></span>${home}
    <div class="traits"><span>${genre.perk}</span><span>${genre.drawback}</span></div></div></article>`;
}
function styleDetails(name){
  const m=run.crew.find(m=>m.name===name)||candidate(run);
  if(!m||m.name!==name)return;
  dialog(m.name+" · styles",'<p>All learned styles apply together. Repeating a style gives no extra bonus.</p><div class="guide-entries">'+
    stylesOf(m).map(g=>'<article class="entry"><strong>'+GENRES[g].name+'</strong><p>'+GENRES[g].perk+'</p><p>'+GENRES[g].drawback+'</p></article>').join("")+'</div>');
}
function venueInfo(){
  const n=current(run),taste=venueTaste(run,showTrack());
  return '<p class="venue-taste"><b>Likes '+n.likes.map(g=>GENRES[g].name).join(" / ")+'</b> · Avoids '+n.dislikes.map(g=>GENRES[g].name).join(" / ")+
    '<br>'+taste.name+' · '+taste.detail+'</p>';
}
function songStock(){
  return current(run).songStock.map(id=>{
    const t=TRACKS.find(t=>t.id===id),known=run.tracks.includes(id);
    return '<article class="stock"><strong>'+escapeHtml(t.title)+'</strong><p>'+GENRES[t.genre].name+' sheet music. Permanent setlist unlock.</p>'+
      btn("buy-track",known?"Already learned":"Learn · $"+SONG_PRICE,"secondary","data-id="+id,!canBuyTrack(run,id))+'</article>';
  }).join("");
}
function founderPreview(band){
  return '<div class="founders">'+band.map(m=>`<div>${portrait(m)}<strong>${escapeHtml(m.name)}</strong><small>${GENRES[m.genre].name} · ${m.role}</small></div>`).join("")+'</div>';
}
function termsText(t){
  const needs=["$"+t.cash+" after fuel",t.fans+" local fans"];
  if(t.drummer)needs.push("a drummer");
  if(t.strings)needs.push("fresh strings");
  return needs.join(" · ");
}
function showStandard(t){return t.crowd+"% crowd and "+t.accuracy+"% of notes hit";}
function contractPanel(){
  const terms=bookingTerms(run.contract,run.legNumber);
  const fuel=atBookingDesk(run)?leg(run,run.nodes[current(run).links[0]]).cost:0;
  const rows=contractGoals(run,fuel).map(g=>{
    const met=g.value>=g.target,prefix=g.unit||"";
    return `<li class="${met?"met":""}"><b aria-label="${met?"met":"needed"}">${met?"✓":"○"}</b>
      ${g.label} <strong>${prefix}${g.value} / ${prefix}${g.target}</strong></li>`;
  }).join("");
  return `<section class="rider"><div class="between"><h3>${terms.name}</h3><span class="chip">+$${terms.reward} bonus</span></div>
    <ul>${rows}</ul><small>Qualify before the final drive. At the venue, finish with ${showStandard(terms)}.</small></section>`;
}
function bookingDesk(){
  if(!atBookingDesk(run))return "";
  const t=CONTRACTS[run.contract],offers=[btn("warmup","Play a warm-up show","secondary")];
  if(t.drummer&&!run.crew.some(m=>m.role==="Drums")){
    const name=CREW[sessionDrummer(run)][0];
    if(run.crew.length<6)offers.push(btn("hire","Hire "+name+" · $65","secondary","",run.cash<=65));
    else run.crew.forEach((m,i)=>offers.push(btn("hire","Replace "+escapeHtml(m.name)+" with "+name+" · $65","secondary","data-id="+i,run.cash<=65)));
  }
  if(t.strings&&!run.cargo.includes("strings")){
    const price=PRODUCTS.strings.price;
    if(run.cargo.length<VEHICLES[run.vehicle].trunk)offers.push(btn("supply","Buy fresh strings · $"+price,"secondary","",run.cash<=price));
    else run.cargo.forEach((item,i)=>offers.push(btn("supply","Replace "+PRODUCTS[item].name+" with strings · $"+price,"secondary","data-id="+i,run.cash<=price)));
  }
  return '<section class="rider"><p>Warm-up shows earn cash and local fans. A failed set costs $30 and can cost a bandmate.</p><div class="booking-offers">'+offers.join("")+'</div></section>';
}
function internationalOffer(){
  if(run.phase!=="encore")return;
  const country=nextCountry(run),legNumber=run.legNumber+1;
  const choices=Object.keys(CONTRACTS).map(id=>{
    const t=bookingTerms(id,legNumber);
    return btn("cross",`<span><b>${t.name} · +$${t.reward}</b><br>${termsText(t)}<br>Finale · ${showStandard(t)}</span>`,"choice-btn","data-id="+id);
  }).join("");
  dialog("Book the next leg",`<p>Leg ${legNumber} takes you to ${COUNTRIES[country].name} for ${routeLayers(country,legNumber).length-1} stops. Take your lineup, van, cash and gear with you. Build a new local following for this booking.</p><div class="choices">${choices}</div>`);
}
let setupStep=0,inventoryTab="band";
function setup(){
  const c=COUNTRIES[draft.country],v=VEHICLES[draft.vehicle];
  const selector=(action,id,name,info,selected)=>btn(action,"<b>"+name+"</b><small>"+info+"</small>","selector"+(selected?" selected":""),'data-id="'+id+'" aria-pressed="'+selected+'"');
  const starters=startingCrew(draft.mode,draft.genre,draft.founders);
  let content="";
  if(setupStep===0){
    content='<label class="field">Band name<input id="band-name" maxlength="32" value="'+escapeHtml(draft.name)+'"></label>'+
      '<span class="field">Tour mode</span><div class="selector-list">'+
      selector("mode","normal","Normal","Random duo · one card",draft.mode==="normal")+
      selector("mode","starter","Starter","Shared genre · three cards",draft.mode==="starter")+'</div>';
    if(draft.mode==="starter")content+='<span class="field">Starting genre</span><div class="tabs">'+GENRE_IDS.map(id=>
      btn("genre",GENRES[id].name,draft.genre===id?"active":"","data-id="+id)).join("")+
      '</div><p class="genre-tradeoff">'+GENRES[draft.genre].perk+' · '+GENRES[draft.genre].drawback+'</p>';
    content+=btn("founders","View starting lineup","secondary");
  }else if(setupStep===1){
    content='<span class="field">Country</span><div class="selector-list">'+Object.entries(COUNTRIES).map(([id,c])=>
      selector("country",id,c.name,c.layers.length-1+" tour stops",draft.country===id)).join("")+'</div>'+
      '<span class="field">Vehicle</span><div class="selector-list">'+Object.entries(VEHICLES).map(([id,v])=>
      selector("vehicle",id,v.name,v.mpg+" MPG · "+v.trunk+" slots",draft.vehicle===id)).join("")+'</div>'+
      '<p>'+v.perk+'</p><p class="micro">'+v.speed+' MPH · '+c.ends+'</p>';
  }else{
    const t=CONTRACTS[draft.contract];
    content='<span class="field">Final booking</span><div class="selector-list">'+Object.entries(CONTRACTS).map(([id,t])=>
      selector("contract",id,t.name,"+$"+t.reward+" bonus",draft.contract===id)).join("")+'</div>'+
      '<p class="contract-brief">Entry · '+termsText(t)+'<br>Finale · '+showStandard(t)+'</p>';
  }
  const navigation=btn(setupStep?"setup-step":"home",setupStep?"Previous":"Main menu","secondary",setupStep?'data-id="'+(setupStep-1)+'"':"")+
    (setupStep===2?btn("launch","Book the tour","primary"):btn("setup-step","Next "+ic("arrow"),"primary",'data-id="'+(setupStep+1)+'"'));
  const preview=setupStep===1?vanArt(draft.vehicle)+'<h3>'+v.name+'</h3>':
    '<h3>Starting lineup</h3>'+founderPreview(starters)+lineupBonus(starters)+'<p class="deck-list">'+startingCards(draft.mode).map(id=>CARD_NAMES[id]).join(" · ")+'</p>';
  screen("setup",line("TOUR HQ","NEW TOUR")+'<div class="setup"><section class="panel setup-form" data-step="'+setupStep+'"><h2>Start a tour</h2>'+
    '<nav class="tabs" aria-label="Tour setup">'+["Band","Route","Booking"].map((name,i)=>
      btn("setup-step",name,setupStep===i?"active":"","data-id="+i)).join("")+'</nav>'+
    '<div class="setup-body">'+content+'</div><div class="actions">'+navigation+'</div></section>'+
    '<aside class="box setup-preview">'+preview+'</aside></div>');
}
function hud(){return '<div class="hud"><span class="chip">'+ic("cash")+'$'+Math.max(0,run.cash)+'</span><span class="chip">'+run.fans+' fans</span><span class="chip">'+ic("crew")+run.crew.length+'/'+run.capacity+'</span>'+btn("inventory",ic("amp")+'Band & gear',"chip")+'</div>';}
function heading(title,kicker){return '<div class="topline"><div><span class="label">'+escapeHtml(kicker)+'</span><h1 class="title">'+escapeHtml(title)+'</h1></div>'+hud()+'</div>';}
function mapDrawing(){
  const c=COUNTRIES[run.country],here=current(run),available=here.links;
  const paths=run.nodes.flatMap(n=>n.links.map(id=>{const d=run.nodes[id];return '<path class="route-path '+(n.id===here.id&&canTravel(run,id)?"next":"")+'" d="M'+n.x+' '+n.y+' L'+d.x+' '+d.y+'"/>';})).join("");
  const nodes=run.nodes.map(n=>{
    const next=available.includes(n.id)&&canTravel(run,n.id),visited=run.path.includes(n.id),hereNow=n.id===run.pos;
    const fill=hereNow?"#9baf7a":next?"#a74725":visited?"#68725c":"#34372e",stroke=hereNow?"#e0edc6":next?"#ff9763":"#777b68";
    return '<g class="map-node '+(next?"available":"")+'" '+(next?'role="button" tabindex="0" data-action="travel" data-id="'+n.id+'" aria-label="Travel to '+n.city+'"':"")+'><title>'+n.city+', '+n.region+' · '+TYPE[n.type][0]+'</title><circle cx="'+n.x+'" cy="'+n.y+'" r="13" fill="'+fill+'" stroke="'+stroke+'" stroke-width="2"/><text class="map-symbol" x="'+n.x+'" y="'+n.y+'">'+TYPE[n.type][1]+'</text><text class="map-label" text-anchor="middle" x="'+n.x+'" y="'+(n.y+29)+'">'+n.abbr+'</text></g>';
  }).join("");
  return '<div class="map-wrap"><svg viewBox="0 0 950 395" aria-label="'+c.name+' tour route"><polygon points="'+c.outline+'" fill="#393d30" stroke="#696c56" stroke-width="2"/>'+paths+nodes+'</svg></div>';
}
function stopName(n){return n.type==="shop"?SHOPS[n.shop]:TYPE[n.type][0];}
function mapView(){
  const c=COUNTRIES[run.country],n=current(run);
  const stops=n.links.map(id=>{
    const dest=run.nodes[id],trip=leg(run,dest),locked=!canTravel(run,id);
    return btn("travel",`<span class="label">${TYPE[dest.type][1]} ${stopName(dest)}</span>
      <strong>${dest.city}, ${dest.abbr}</strong><small>${dest.region} · ${trip.miles} mi · $${trip.cost} fuel</small>
      ${locked?'<span class="lock-note">Booking requirements unmet</span>':""}`,"stop","data-id="+id,locked);
  }).join("");
  screen("run",line(run.legNumber>1?"FOREVER TOUR":"TOUR MAP",escapeHtml(run.name))+
    heading(c.name+" tour",`Leg ${run.legNumber} · Stop ${n.depth} / ${run.nodes.at(-1).depth} · ${n.city}, ${n.abbr}`)+mapDrawing()+
    '<div class="map-toolbar"><span>★ Home / finale</span><span>♪ Show</span><span>$ Shop</span><span>? Unknown</span></div>'+
    '<div class="desk-head"><h2>Next stops</h2></div><div class="stops">'+stops+'</div><div class="map-actions">'+btn("contract-info","Booking contract")+(atBookingDesk(run)?btn("booking-desk","Final booking desk","primary"):"")+btn("home",ic("back")+"Main menu")+"</div>");
}
function vanArt(id){
  return '<div class="vehicle-sprite sprite-'+id+'" role="img" aria-label="'+VEHICLES[id].name+'"></div>';
}
function travel(id){
  if(view!=="run"||!canTravel(run,id))return;
  const d=run.nodes[id],t=leg(run,d);
  screen("travel",line("ON THE ROAD",VEHICLES[run.vehicle].name)+'<section class="panel"><span class="label">'+escapeHtml(current(run).city)+' → '+d.city+'</span><h2>Bound for '+d.region+'</h2><p>'+t.miles+' miles · '+t.hours.toFixed(1)+' hours · $'+t.cost+' fuel</p><div class="travel">'+vanArt(run.vehicle)+'</div></section>');
  travelTimer=setTimeout(()=>{travelTimer=null;arrival(run,id);save();renderRun();},settings.motion?1700:230);
}
function renderRun(){
  if(!run)return menu();if(run.phase==="map")return mapView();
  if(["encore","won","lost"].includes(run.phase))return ending();
  const n=current(run),header=line("ON TOUR",escapeHtml(run.name))+heading(n.city+", "+n.abbr,(run.phase==="warmup"?"Warm-up show":stopName(n))+" · "+n.region);
  if(run.phase==="homecoming"){
    screen("run",header+'<section class="panel event"><span class="label">Crew decision</span><h2>Back home</h2><p>'+escapeHtml(run.pendingHome)+' wants to stay in their hometown. A $40 bonus will keep them on the tour.</p><div class="actions">'+btn("keep","Offer $40","primary","",run.cash<40)+btn("leave","Say goodbye")+'</div></section>');return;
  }
  if(run.phase==="result"){
    screen("run",header+'<section class="panel event"><span class="label">Stop complete</span><h2>'+escapeHtml(run.result.title)+'</h2><p>'+escapeHtml(run.result.body)+'</p>'+btn("route","Back to the map "+ic("arrow"),"primary")+'</section>');return;
  }
  if(run.phase==="stop"&&n.type==="shop"){
    screen("run",header+'<section class="panel shop-panel"><h2>'+SHOPS[n.shop]+'</h2><p>Cash on hand · $'+run.cash+' &nbsp; / &nbsp; Trunk · '+run.cargo.length+'/'+VEHICLES[run.vehicle].trunk+'</p><div class="store-grid">'+STOCK[n.shop].map(id=>{
      const p=PRODUCTS[id],sold=run.stockBought.includes(id);return '<div class="stock"><strong>'+p.name+'</strong><p>'+p.detail+'</p>'+btn("buy",sold?"Sold out":canBuy(run,id)?"Buy · $"+p.price:"Unavailable · $"+p.price,"secondary","data-id="+id,!canBuy(run,id))+'</div>';
    }).join("")+(n.shop==="music"?songStock():"")+'</div>'+btn("shopdone","Leave shop "+ic("arrow"),"primary")+'</section>');return;
  }
  if(run.phase==="stop"&&n.type==="event"){
    const [title,description,choices]=eventData(run);
    const guest=["hitch","session"].includes(n.event)?candidate(run):null;
    const preview=guest?'<div class="recruit-preview">'+musicianCard(guest)+(run.crew.length<6?'<div class="field">With this recruit</div>'+lineupBonus([...run.crew,guest]):"")+'</div>':"";
    screen("run",header+'<section class="panel event"><span class="label">Roadside encounter</span><h2>'+escapeHtml(title)+'</h2><p>'+escapeHtml(description)+'</p>'+preview+(guest?btn("recruit-details","Meet "+escapeHtml(guest.name),"secondary recruit-details"):"")+'<div class="choices">'+choices.map(([id,t,c,ok])=>btn("choose",escapeHtml(t)+"<small>"+escapeHtml(c)+"</small>","choice-btn","data-id="+id,!ok)).join("")+'</div></section>');return;
  }
  renderSoundcheck(n,header);

}
function effectText(effect){return {Heckler:"A heckler makes misses cost more crowd energy.","Sprained knee":"A sprained knee shortens your timing window.","House crowd":"The house crowd starts with extra energy."}[effect];}
let soundcheckTab="controls";
function renderSoundcheck(n,header){
  let content="";
  if(soundcheckTab==="controls")content='<div class="lineup-keys">'+showLanes(run.crew).map(({label,musician})=>
    '<span><kbd>'+label+'</kbd> '+escapeHtml(musician.name)+' · '+escapeHtml(musician.role)+'</span>').join("")+
    '</div><p>Hit the key or tap its lane when the note?s center reaches the gold band for perfect timing. Green counts as on beat.</p>';
  if(soundcheckTab==="tracks")content=venueInfo()+trackPicker();
  if(soundcheckTab==="cards")content='<p>Use the numbered keys or tap a card once per show.</p>'+
    run.cards.map((id,i)=>'<span class="tag">'+(i+1)+' · '+CARD_NAMES[id]+'</span>').join("");
  if(soundcheckTab==="lineup")content=btn("lineup-info",chemistry(run.crew).name)+
    '<div class="check-musicians">'+run.crew.map(m=>'<span>'+escapeHtml(m.name)+' · '+GENRES[m.genre].name+'</span>').join("")+'</div>';
  screen("run",header+'<section class="panel event soundcheck-panel"><span class="label">'+
    (run.phase==="warmup"?"Warm-up show":n.type==="final"?"Final show":"Tonight’s set")+'</span><h2>'+escapeHtml(showTrack().title)+'</h2>'+
    '<p>'+GENRES[showTrack().genre].name+' · '+Math.round(showTrack().duration)+' sec · '+Math.round(showTrack().bpm)+' BPM · '+effectText(n.effect)+'</p><nav class="tabs" aria-label="Soundcheck">'+
    [["controls","Controls"],["tracks","Setlist"],["cards","Cards"],["lineup","Lineup"]].map(([id,label])=>
      btn("soundcheck-tab",label,soundcheckTab===id?"active":"","data-id="+id)).join("")+'</nav>'+
    '<div class="soundcheck-details">'+content+'</div><p>Finish with '+showStandard(showTargets(run))+'.</p>'+
    '<div class="actions">'+btn("play",ic("play")+"Start set","primary")+btn("venue-info","Venue tastes")+
    (run.phase==="warmup"?btn("backdesk","Back to booking desk"):"")+'</div></section>');
}
function inventory(){
  if(!run||!["map","result","stop","homecoming","warmup"].includes(run.phase))return;
  const v=VEHICLES[run.vehicle],counts={};
  run.cargo.forEach(id=>counts[id]=(counts[id]||0)+1);
  let content="";
  if(inventoryTab==="band")content='<div class="between band-summary"><span class="label">'+run.crew.length+' / '+run.capacity+' seats</span>'+btn("lineup-info",chemistry(run.crew).name,"secondary")+'</div>'+
    '<div class="roster">'+run.crew.map(musicianCard).join("")+'</div>';
  if(inventoryTab==="gear")content='<span class="label">'+v.name+' · '+v.mpg+' MPG · '+v.speed+' MPH</span>'+
    '<h3>Trunk · '+run.cargo.length+' / '+v.trunk+'</h3><div class="store-grid">'+
    (Object.entries(counts).map(([id,count])=>'<div class="stock"><strong>'+PRODUCTS[id].name+' ×'+count+'</strong><p>'+
      PRODUCTS[id].detail+'</p>'+(['snacks','coffee'].includes(id)?btn("use","Use item","secondary","data-id="+id):"")+'</div>').join("")||'<p>The trunk is empty.</p>')+'</div>';
  if(inventoryTab==="cards")content='<h3>Show cards</h3><p>Each card refreshes for the next show.</p><div class="card-list">'+run.cards.map((id,i)=>
    '<article class="entry"><strong>'+(i+1)+' · '+CARD_NAMES[id]+'</strong><p>'+({ballad:"Raise crowd energy by 22.",shield:"Widen timing for eight seconds.",chant:"Double crowd gain on your next five hits."}[id])+'</p></article>').join("")+'</div>';
  if(inventoryTab==="tracks")content='<h3>Setlist · '+run.tracks.length+' / '+TRACKS.length+'</h3><p>Musicians bring songs. Find more at ? stops and music stores.</p><div class="card-list">'+ownedTracks(run).map(t=>
    '<article class="entry"><strong>'+escapeHtml(t.title)+'</strong><p>'+GENRES[t.genre].name+' · '+Math.round(t.bpm)+' BPM</p></article>').join("")+'</div>';
  screen("inventory",line("BAND & GEAR",escapeHtml(run.name))+'<div class="topline"><h1 class="title">'+escapeHtml(run.name)+'</h1>'+
    btn("backrun",ic("back")+"Back to stop")+'</div><section class="box inventory-panel"><nav class="tabs" aria-label="Inventory">'+
    [["band","Band"],["gear","Gear"],["cards","Cards"],["tracks","Setlist"]].map(([id,label])=>
      btn("inventory-tab",label,inventoryTab===id?"active":"","data-id="+id)).join("")+'</nav>'+content+'</section>');
}
function ending(){
  const encore=run.phase==="encore",lost=run.phase==="lost";
  const name=COUNTRIES[run.country].name,completed=run.legNumber-(lost?1:0);
  const next=nextCountry(run),dates=routeLayers(next,run.legNumber+1).length-1;
  const title=encore?"Headliner contract complete":lost?"End of the road":"Tour complete";
  const actions=encore
    ?btn("international","Go international · Forever mode","primary")+btn("retire","End tour")+btn("home","Main menu")
    :btn("new","Book another tour","primary")+btn("home","Main menu");
  screen("ending",line("TOUR REPORT",escapeHtml(run.name))+`<section class="panel ending">
    <span class="label">Leg ${run.legNumber} · ${name}</span><h2>${title}</h2>
    <p>${escapeHtml(run.result?.body||"The tour has ended.")}</p>
    <div class="hud"><span class="chip">${completed} legs complete</span><span class="chip">${run.fans} fans</span>
    <span class="chip">${run.shows} shows</span><span class="chip">${run.miles} miles</span>
    <span class="chip">$${Math.max(0,run.cash)} left</span></div>
    ${encore?`<p>Call it here, or take the band to ${COUNTRIES[next].name} for ${dates} stops and a new contract.</p>`:""}
    <div class="soundcheck actions">${actions}</div></section>`);
}

const HIT_POSITION=24,NOTE_TRAVEL_TIME=1.5,PERFECT_WINDOW=.075;
function showLanes(band){
  const drummer=band.find(m=>m.role==="Drums");
  const lanes=band.filter(m=>m!==drummer).map((musician,i)=>{
    const key="asdfgh"[i];
    return {musician,key,label:key.toUpperCase()};
  });
  if(drummer)lanes.push({musician:drummer,key:" ",label:"Space"});
  return lanes;
}
function laneButtons(lanes){
  return lanes.map(({musician,key,label},i)=>{
    const name=escapeHtml(musician.name),role=escapeHtml(musician.role);
    return `<button class="lane${key===" "?" drum-lane":""}" data-lane="${i}" aria-label="${name}, ${role}, ${label}">
      <span class="lane-heading">${portrait(musician)}<strong>${role}</strong><small>${name.split(" ")[0]}</small></span>
      <span class="hit-zone" aria-hidden="true"></span>
      <span class="perfect-zone" aria-hidden="true"><span>Perfect</span></span>
      <span class="hit-center" aria-hidden="true"></span>
      <kbd>${label}</kbd></button>`;
  }).join("");
}
function playSet(practice){
  if(live||(!practice&&run?.phase!=="warmup"&&(run?.phase!=="stop"||!["show","final"].includes(current(run).type))))return;
  document.querySelectorAll("audio").forEach(a=>a.pause());
  const activeTour=run&&!["won","lost"].includes(run.phase);
  const band=practice&&!activeTour?[0,1,2].map(i=>member(i)):run.crew;
  const lanes=showLanes(band),effect=practice?"House crowd":current(run).effect;
  const bonus=chemistry(band);
  const avg=key=>band.reduce((s,m)=>s+m[key],0)/band.length;
  const talent=avg("talent")+(!practice&&run.cargo.includes("strings")?1:0);
  const chart=[],indices=lanes.map((_,i)=>i);
  let upcoming=[];
  const track=showTrack(practice);
  const taste=practice?{opening:0}:venueTaste(run,track);
  for(const [beat,time] of track.beats.entries()){
    if(time<1.5||time>track.duration-.7||beat%8===7)continue;
    if(!upcoming.length)upcoming=shuffled(indices);
    chart.push({time,lane:upcoming.pop(),done:false,el:null});
  }
  const audio=new Audio(track.file);audio.preload="auto";audio.volume=settings.volume/100;audio.muted=!settings.sound;
  const cards=practice?["ballad","shield","chant"]:[...run.cards];
  live={practice,audio,track,lanes,chart,cards,used:[],hits:0,combo:0,crowd:(effect==="House crowd"?52:42)+bonus.opening+taste.opening,effect,window:.121+talent*.01-(effect==="Sprained knee" ? .035 : 0),gain:1.3+avg("stamina")*.18+bonus.hit,boost:0,shieldUntil:0,paused:false,ready:false,raf:0};
  screen("live",line(practice?"PRACTICE SET":"LIVE SHOW",practice?"SOUNDCHECK":escapeHtml(run.name))+'<div class="topline"><div><span class="label">'+(practice?"Rehearsal room":escapeHtml(current(run).city))+'</span><h1 class="title">'+escapeHtml(track.title)+'</h1></div>'+btn("pause","Pause set")+'</div><div class="show-grid"><div class="stage is-paused" style="--hit-position:'+HIT_POSITION+'%;--crowd-beat:'+(60/track.bpm).toFixed(3)+'s" aria-label="Rhythm lanes. Aim the center of each note at the gold perfect band.">'+crowdBackdrop()+''+laneButtons(lanes)+'</div><aside class="box"><span class="label">Crowd meter</span><h2 id="crowd">0%</h2><div class="meter"><i id="crowd-bar"></i></div><div class="between"><span class="chip" id="combo">0 combo</span><span class="micro" id="clock">0:'+String(Math.ceil(track.duration)).padStart(2,"0")+'</span></div><p id="judgment" aria-live="off">Aim for the gold band</p><div class="entry"><strong>'+effect+'</strong><p>'+effectText(effect)+'</p></div><div class="show-cards" aria-label="Show cards. Use number keys one to three.">'+cards.map((id,i)=>btn("card",(i+1)+" · "+CARD_NAMES[id],"secondary",'id="card-'+id+'" data-id="'+id+'"')).join("")+'</div></aside></div>');

  updateTimingZones(main.querySelectorAll(".lane"));
  const session=live;
  audio.addEventListener("error",()=>{if(live!==session)return;pauseSet();dialog("Audio unavailable","<p>The show track could not be loaded. Return to the checkpoint and try again.</p>"+btn("quitset","Leave set","primary"));},{once:true});
  audio.addEventListener("ended",()=>{if(live===session)finishSet();},{once:true});
  startPlayback();updateScore();
}
function startPlayback(){const s=live;if(!s)return;s.paused=false;s.audio.play().then(()=>{if(live!==s||s.paused)return;s.ready=true;document.querySelector(".stage")?.classList.remove("is-paused");cancelAnimationFrame(s.raf);frame();}).catch(()=>{if(live===s&&!s.paused){pauseSet();dialog("Set paused",'<p>Press resume to start the track.</p>'+btn("resume","Resume","primary")+btn("quitset","Leave set"));}});}
function pauseSet(){if(!live)return;live.paused=true;live.audio.pause();cancelAnimationFrame(live.raf);document.querySelector(".stage")?.classList.add("is-paused");}
function pauseMenu(){if(!live)return;pauseSet();dialog("Set paused",'<div class="actions">'+btn("resume",ic("play")+"Resume set","primary")+btn("quitset","Leave set")+'</div>');}
function updateScore(){if(!live)return;document.querySelector("#crowd").textContent=Math.round(live.crowd)+"%";document.querySelector("#crowd-bar").style.width=live.crowd+"%";document.querySelector("#combo").textContent=live.combo+" combo";document.querySelector(".stage").style.setProperty("--crowd-lift",(2+live.crowd/16)+"px");}
function adjust(n){live.crowd=Math.min(100,Math.max(0,live.crowd+n));}
function judge(msg){document.querySelector("#judgment").textContent=msg;updateScore();}
function timing(lane){return live.window+styleValue(live.lanes[lane].musician,"window")+(live.shieldUntil>live.audio.currentTime ? .08 : 0);}
function perfectTiming(lane){return Math.min(PERFECT_WINDOW,timing(lane));}
function updateTimingZones(lanes){
  lanes.forEach((el,i)=>{
    const scale=2*(100-HIT_POSITION)/NOTE_TRAVEL_TIME;
    el.style.setProperty("--hit-height",(timing(i)*scale)+"%");
    el.style.setProperty("--perfect-height",(perfectTiming(i)*scale)+"%");
  });
}
function crowdBackdrop(){
  return '<div class="show-backdrop" aria-hidden="true"><div class="crowd-room"></div><div class="crowd-front">'+
    Array.from({length:6},(_,i)=>'<span class="crowd-cluster" style="left:'+(i*16.66-2)+'%;background-position:'+(i*20)+'% 100%;--sway:'+(i%2?-1:1)+';animation-delay:-'+(i*.19)+'s"></span>').join("")+'</div></div>';
}
function flashLane(el,kind){
  clearTimeout(el.feedbackTimer);
  el.classList.remove("hit-perfect","hit-good","hit-miss");
  el.classList.add("flash",kind);
  el.feedbackTimer=setTimeout(()=>el.classList.remove("flash",kind),170);
}
function frame(){
  const s=live;if(!s||s.paused)return;
  const t=s.audio.currentTime,lanes=main.querySelectorAll(".lane");
  updateTimingZones(lanes);
  for(const n of s.chart){
    if(n.done||n.time-t>NOTE_TRAVEL_TIME)continue;
    if(t-n.time>timing(n.lane)){
      const penalty=styleValue(s.lanes[n.lane].musician,"miss");
      n.done=true;n.el?.remove();s.combo=0;adjust((s.effect==="Heckler"?-4:-2.6)-penalty);flashLane(lanes[n.lane],"hit-miss");judge("Miss");continue;
    }
    if(!n.el){n.el=document.createElement("i");n.el.className="beat";lanes[n.lane].append(n.el);}
    n.el.style.bottom=(HIT_POSITION+(n.time-t)*(100-HIT_POSITION)/NOTE_TRAVEL_TIME)+"%";
  }
  const remain=Math.max(0,Math.ceil(s.track.duration-t));document.querySelector("#clock").textContent="0:"+String(remain).padStart(2,"0");
  s.raf=requestAnimationFrame(frame);
}
function hit(lane){
  const s=live;if(!s||!s.ready||s.paused||modal.open)return;
  const time=s.audio.currentTime,el=main.querySelector('[data-lane="'+lane+'"]');
  const target=s.chart.filter(n=>!n.done&&n.lane===lane&&Math.abs(n.time-time)<=timing(lane)).sort((a,b)=>Math.abs(a.time-time)-Math.abs(b.time-time))[0];
  if(!target){s.combo=0;adjust(-1.8-styleValue(s.lanes[lane].musician,"miss"));flashLane(el,"hit-miss");judge("Off beat");return;}
  target.done=true;target.el?.remove();s.hits++;s.combo++;const perfect=Math.abs(time-target.time)<perfectTiming(lane);
  const m=s.lanes[lane].musician;
  const gain=s.gain+styleValue(m,"hit")+(perfect ? .6+styleValue(m,"perfect") : styleValue(m,"ordinary"));
  flashLane(el,perfect?"hit-perfect":"hit-good");
  adjust(gain*(s.boost>0?2:1));s.boost=Math.max(0,s.boost-1);judge(perfect?"Perfect!":time<target.time?"Early · on beat":"Late · on beat");
}
function useCard(id){const s=live;if(!s||!s.ready||s.paused||!s.cards.includes(id)||s.used.includes(id))return;
  s.used.push(id);if(id==="ballad")adjust(22);if(id==="shield")s.shieldUntil=s.audio.currentTime+8;if(id==="chant")s.boost=5;
  document.querySelector("#card-"+id).disabled=true;judge(CARD_NAMES[id]+"!");
}
function discardSet(){if(!live)return;cancelAnimationFrame(live.raf);const audio=live.audio;live=null;audio.pause();audio.removeAttribute("src");audio.load();}
function finishSet(){const s=live;if(!s)return;discardSet();if(modal.open)modal.close();
  if(s.practice){menu();dialog("Practice complete",'<p>You hit '+s.hits+' of '+s.chart.length+' notes and finished with '+Math.round(s.crowd)+'% crowd.</p><div class="actions">'+btn("practice","Practice again","primary")+btn("close","Main menu")+'</div>');}
  else{settleShow(run,s.crowd,s.hits,s.chart.length,s.track.id);save();renderRun();}
}
function settingsDialog(){if(live)pauseSet();dialog("Settings",'<div class="settings-row"><label for="volume">Volume <span id="volume-value">'+settings.volume+'%</span></label><input class="slider" id="volume" type="range" min="0" max="100" value="'+settings.volume+'"></div><div class="settings-row between"><span>Game sound</span>'+btn("pref-sound",settings.sound?"On":"Off")+'</div><div class="settings-row between"><span>Animations</span>'+btn("motion",settings.motion?"On":"Off")+'</div><p class="note">Preferences are saved on this device.</p>');}
function closeModal(){modal.close();if(live&&live.paused)startPlayback();}
function begin(){run=newRun(draft.name,draft.country,draft.vehicle,draft.mode,draft.genre,draft.founders,draft.contract);save();renderRun();}
function action(name,id){
  switch(name){
    case "sound":settings.sound=!settings.sound;prefs();break;
    case "settings":settingsDialog();break;
    case "pref-sound":settings.sound=!settings.sound;prefs();settingsDialog();break;
    case "motion":settings.motion=!settings.motion;prefs();settingsDialog();break;
    case "close":closeModal();break;
    case "home":if(view==="travel"){toast("Arriving at the next stop…");break;}if(live){pauseMenu();break;}menu();break;
    case "new":setupStep=0;draft={name:"Dead Air Club",country:"US",vehicle:"van",mode:"normal",genre:"punk",contract:"club",founders:rollFounders()};setup();break;
    case "soundcheck-tab":soundcheckTab=id;renderRun();break;
    case "styles":styleDetails(id);break;
    case "venue-info":dialog("Venue tastes",venueInfo());break;
    case "practice-tracks":dialog("Choose practice track",trackPicker(true)+btn("practice","Play practice set","primary"));break;
    case "recruit-details":{const guest=candidate(run);if(guest)dialog(guest.name,'<div class="recruit-preview">'+musicianCard(guest)+lineupBonus([...run.crew,guest])+'</div>');break;}
    case "setup-step":setupStep=Number(id);setup();break;
    case "inventory-tab":inventoryTab=id;inventory();break;
    case "lineup-info":dialog("Lineup bonus",lineupBonus(run.crew));break;
    case "founders":dialog("Starting lineup",founderPreview(startingCrew(draft.mode,draft.genre,draft.founders))+lineupBonus(startingCrew(draft.mode,draft.genre,draft.founders)));break;
    case "contract-info":dialog("Booking contract",contractPanel());break;
    case "booking-desk":dialog("Final booking desk",bookingDesk());break;
    case "mode":draft.mode=id;setup();break;
    case "contract":draft.contract=id;setup();break;
    case "warmup":if(startWarmup(run)){modal.close();save();renderRun();}break;
    case "backdesk":if(run.phase==="warmup"){run.phase="map";save();renderRun();}break;
    case "hire":if(hireDrummer(run,id===undefined?-1:Number(id))){save();renderRun();dialog("Final booking desk",bookingDesk());}break;
    case "supply":if(stockStrings(run,id===undefined?-1:Number(id))){save();renderRun();dialog("Final booking desk",bookingDesk());}break;
    case "international":internationalOffer();break;
    case "cross":if(goInternational(run,id)){modal.close();save();renderRun();}break;
    case "retire":if(run.phase==="encore"){run.phase="won";save();renderRun();}break;
    case "genre":draft.genre=id;setup();break;
    case "country":draft.country=id;setup();break;
    case "vehicle":draft.vehicle=id;setup();break;
    case "launch":if(run&&!["won","lost"].includes(run.phase))dialog("Replace checkpoint?",'<p>Booking this tour replaces the saved run for '+escapeHtml(run.name)+'.</p><div class="actions">'+btn("replace","Replace & start","primary")+btn("close","Keep checkpoint")+'</div>');else begin();break;
    case "replace":modal.close();begin();break;
    case "continue":case "backrun":renderRun();break;
    case "guide":guide(id);break;
    case "travel":travel(Number(id));break;
    case "inventory":inventory();break;
    case "use":if(useItem(run,id)){save();inventory();toast("The band recovered stamina.");}break;
    case "buy":if(purchase(run,id)){save();renderRun();toast(PRODUCTS[id].name+" purchased.");}break;
    case "buy-track":if(purchaseTrack(run,id)){save();renderRun();toast("Song added to your setlist.");}break;
    case "choose":if(chooseEvent(run,id)){save();renderRun();}break;
    case "keep":case "leave":if(hometown(run,name==="keep")){save();renderRun();}break;
    case "shopdone":if(run.phase==="stop"&&current(run).type==="shop"){run.phase="map";save();renderRun();}break;
    case "route":if(run.phase==="result"){run.phase="map";save();renderRun();}break;
    case "play":playSet(false);break;
    case "practice":modal.close();playSet(true);break;
    case "pause":pauseMenu();break;
    case "resume":closeModal();break;
    case "quitset":{const practice=live?.practice;discardSet();modal.close();if(practice)menu();else renderRun();break;}
    case "card":useCard(id);break;
  }
}
document.addEventListener("click",e=>{const el=e.target.closest("[data-action]");if(el&&!el.disabled)action(el.dataset.action,el.dataset.id);});
document.addEventListener("pointerdown",e=>{const el=e.target.closest("[data-lane]");if(el){e.preventDefault();hit(Number(el.dataset.lane));}});
document.addEventListener("change",e=>{
  if(!e.target.matches("[data-track]")||live)return;
  if(!selectableTracks(e.target.dataset.track==="practice").some(t=>t.id===e.target.value))return;
  if(e.target.dataset.track==="practice"){practiceTrack=e.target.value;action("practice-tracks");}
  else{run.showTrack=e.target.value;save();renderRun();}
});
document.addEventListener("input",e=>{if(e.target.id==="band-name")draft.name=e.target.value;if(e.target.id==="volume"){settings.volume=Number(e.target.value);document.querySelector("#volume-value").textContent=settings.volume+"%";prefs();}});
document.addEventListener("keydown",e=>{
  if(live&&!modal.open){const key=e.key.toLowerCase();
    const lane=live.lanes.findIndex(binding=>binding.key===key);
    if(lane>=0){e.preventDefault();if(!e.repeat)hit(lane);return;}
    if(["1","2","3"].includes(key)){e.preventDefault();if(!e.repeat)useCard(live.cards[Number(key)-1]);return;}
    if(key==="escape"){e.preventDefault();pauseMenu();return;}
  }
  if((e.key==="Enter"||e.key===" ")&&e.target.matches(".map-node.available")){e.preventDefault();action("travel",e.target.dataset.id);}
});
modal.addEventListener("cancel",e=>{e.preventDefault();closeModal();});
modal.addEventListener("close",()=>modal.querySelectorAll("audio").forEach(a=>a.pause()));
document.addEventListener("visibilitychange",()=>{if(document.hidden&&live&&!live.paused)pauseMenu();});
document.querySelectorAll("[data-icon]").forEach(s=>s.outerHTML=ic(s.dataset.icon));soundUI();menu();




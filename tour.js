"use strict";

const VEHICLES = {
  van: { name: "Tour van", mpg: 19, speed: 62, trunk: 6, perk: "Room for a spare tire and a few bad decisions." },
  wagon: { name: "Station wagon", mpg: 28, speed: 72, trunk: 4, perk: "Cheap on gas. Pack light and make good time." },
  bus: { name: "Shuttle bus", mpg: 15, speed: 54, trunk: 10, perk: "A rolling gear locker with room for every amp." }
};
// Each location records its city, region and position on the country map.
const COUNTRIES = {
  US: { name: "United States", ends: "California → New York", unit: "states",
    layers: [
      [["Oakland","California","CA",91,205]],
      [["Reno","Nevada","NV",150,199],["Portland","Oregon","OR",104,97],["Boise","Idaho","ID",216,109]],
      [["Salt Lake City","Utah","UT",250,188],["Phoenix","Arizona","AZ",238,261],["Helena","Montana","MT",310,83]],
      [["Denver","Colorado","CO",354,186],["Albuquerque","New Mexico","NM",339,258],["Cheyenne","Wyoming","WY",333,135]],
      [["Wichita","Kansas","KS",487,196],["Omaha","Nebraska","NE",482,150],["Tulsa","Oklahoma","OK",490,244]],
      [["St. Louis","Missouri","MO",598,196],["Chicago","Illinois","IL",644,139],["Memphis","Tennessee","TN",624,245]],
      [["Pittsburgh","Pennsylvania","PA",789,149],["Richmond","Virginia","VA",789,218],["Cleveland","Ohio","OH",727,162]],
      [["Brooklyn","New York","NY",865,130]]
    ],
    outline:"68,41 146,64 294,82 439,88 562,87 594,97 630,88 650,98 633,120 646,133 658,106 683,100 696,110 680,137 705,123 744,120 762,108 800,100 832,78 847,78 860,49 874,47 893,78 872,104 863,124 846,144 842,160 824,181 812,209 823,218 803,240 778,266 756,283 754,307 777,354 767,366 747,349 731,311 706,300 677,296 646,307 622,303 602,320 583,303 556,301 528,317 505,324 495,349 478,343 464,310 445,293 428,306 414,292 399,275 346,267 345,279 301,272 261,276 211,254 179,249 127,234 112,214 93,203 84,177 70,163 67,139 56,122 55,94" },
  CA: { name: "Canada", ends: "British Columbia → Newfoundland", unit: "regions",
    layers: [
      [["Vancouver","British Columbia","BC",102,259]],
      [["Whitehorse","Yukon","YT",129,99],["Calgary","Alberta","AB",238,260]],
      [["Yellowknife","Northwest Territories","NT",283,126],["Regina","Saskatchewan","SK",333,271]],
      [["Winnipeg","Manitoba","MB",431,278],["Rankin Inlet","Nunavut","NU",441,141]],
      [["Toronto","Ontario","ON",567,304],["Montréal","Quebec","QC",644,247]],
      [["Moncton","New Brunswick","NB",715,271],["Charlottetown","Prince Edward Island","PE",767,240],["Halifax","Nova Scotia","NS",781,292]],
      [["St. John’s","Newfoundland and Labrador","NL",865,205]]
    ],
    outline:"57,56 125,77 222,97 274,87 302,69 351,83 379,76 409,99 458,79 489,103 471,128 443,147 464,171 511,186 543,209 557,186 552,153 574,136 597,148 616,120 639,136 653,161 679,147 699,173 712,154 743,147 735,124 761,141 773,174 804,191 785,211 752,218 724,243 741,249 776,232 801,242 772,263 802,279 781,302 750,288 733,301 714,277 672,276 637,296 604,301 567,330 546,325 566,303 539,295 510,277 483,265 450,290 345,290 225,277 148,263 101,274 83,250 97,230 73,207 86,188 65,167 76,141 63,119 81,105" }
};
const TYPE = { start:["Home base","★"], show:["Live show","♪"], shop:["Shop","$"], event:["Unknown stop","?"], final:["Final show","★"] };
const CONTRACTS={
  club:{name:"Club headliner",cash:75,fans:20,reward:100,crowd:35,accuracy:30},
  theater:{name:"Theater headliner",cash:150,fans:45,drummer:true,reward:240,crowd:50,accuracy:45},
  festival:{name:"Festival headliner",cash:250,fans:70,drummer:true,strings:true,reward:430,crowd:65,accuracy:60}
};
// International bookings add four regional dates between the original stops.
const EXTRA_DATES={
  US:{
    0:[["Redding","California","CA",98,142],["Sacramento","California","CA",119,190]],
    1:[["Twin Falls","Idaho","ID",236,134],["Elko","Nevada","NV",203,176]],
    3:[["Rapid City","South Dakota","SD",418,125],["Amarillo","Texas","TX",420,242]],
    5:[["Louisville","Kentucky","KY",683,211],["Indianapolis","Indiana","IN",684,168]]
  },
  CA:{
    0:[["Kamloops","British Columbia","BC",159,246],["Prince George","British Columbia","BC",157,196]],
    1:[["Edmonton","Alberta","AB",259,211],["Fort McMurray","Alberta","AB",270,168]],
    3:[["Thunder Bay","Ontario","ON",500,263],["Sudbury","Ontario","ON",550,280]],
    4:[["Québec City","Quebec","QC",676,233],["Sherbrooke","Quebec","QC",667,270]]
  }
};
function routeLayers(country,legNumber){
  const layers=COUNTRIES[country].layers;
  if(legNumber===1)return layers;
  return layers.flatMap((places,i)=>EXTRA_DATES[country][i]?[places,EXTRA_DATES[country][i]]:[places]);
}
function bookingTerms(id,legNumber){
  const base=CONTRACTS[id],level=Math.min(legNumber-1,6);
  return {...base,cash:base.cash+level*20,fans:base.fans+level*8,reward:base.reward+level*50,
    crowd:base.crowd+level*2,accuracy:base.accuracy+level*2};
}
function contractGoals(r,fuel=0){
  const t=bookingTerms(r.contract,r.legNumber);
  const goals=[
    {label:fuel?"Cash after final drive":"Cash reserve",value:Math.max(0,r.cash-fuel),target:t.cash,unit:"$"},
    {label:"Fans this leg",value:r.fans-r.fansAtEntry,target:t.fans}
  ];
  if(t.drummer)goals.push({label:"Drummer in lineup",value:Number(r.crew.some(m=>m.role==="Drums")),target:1});
  if(t.strings)goals.push({label:"Fresh strings in trunk",value:Number(r.cargo.includes("strings")),target:1});
  return goals;
}
function canTravel(r,id){
  if(r.phase!=="map"||!current(r).links.includes(id))return false;
  const dest=r.nodes[id];
  return dest.type!=="final"||contractGoals(r,leg(r,dest).cost).every(g=>g.value>=g.target);
}
function atBookingDesk(r){
  return r.phase==="map"&&current(r).links.some(id=>r.nodes[id].type==="final");
}
function startWarmup(r){
  if(!atBookingDesk(r))return false;
  r.phase="warmup";return true;
}
function sessionDrummer(r){
  return CREW.findIndex(([name,role])=>role==="Drums"&&!r.crew.some(m=>m.name===name));
}
function hireDrummer(r,replace=-1){
  if(!atBookingDesk(r)||r.cash<=65||r.crew.some(m=>m.role==="Drums"))return false;
  const i=sessionDrummer(r);
  if(i<0)return false;
  const guest=member(i,current(r).recruitGenre);
  if(r.crew.length===6){
    if(!Number.isInteger(replace)||!r.crew[replace])return false;
    r.crew.splice(replace,1,guest);
  }else{
    r.crew.push(guest);r.capacity=Math.max(r.capacity,r.crew.length);
  }
  r.cash-=65;return true;
}
function stockStrings(r,replace=-1){
  const cost=PRODUCTS.strings.price;
  if(!atBookingDesk(r)||r.cash<=cost||r.cargo.includes("strings"))return false;
  if(r.cargo.length>=VEHICLES[r.vehicle].trunk){
    if(!Number.isInteger(replace)||!r.cargo[replace])return false;
    r.cargo.splice(replace,1,"strings");
  }else r.cargo.push("strings");
  r.cash-=cost;return true;
}
function nextCountry(r){return r.country==="US"?"CA":"US";}
function goInternational(r,contract){
  if(r.phase!=="encore"||!Object.hasOwn(CONTRACTS,contract))return false;
  const country=nextCountry(r),legNumber=r.legNumber+1;
  Object.assign(r,{country,legNumber,contract,nodes:makeRoute(country,legNumber),fansAtEntry:r.fans,
    pos:0,path:[0],phase:"map",result:null,pendingHome:null,stockBought:[]});
  for(const m of r.crew)m.home=null;
  return true;
}
const SHOPS = { gas:"Gas station", music:"Music store", mart:"Walmart" };
const PRODUCTS = {
  tire:{name:"Spare tire",price:25,detail:"Fix one flat without paying for roadside service."},
  coffee:{name:"Coffee flask",price:14,detail:"Restore 2 stamina to every member from Band & gear."},
  fuel:{name:"Gas voucher",price:20,detail:"Automatically cuts $35 from your next drive."},
  strings:{name:"Fresh strings",price:36,detail:"Permanent gear. Add 1 effective talent during shows."},
  shield:{name:"Soundcheck",price:38,detail:"Show card. Widen your timing window for eight seconds."},
  chant:{name:"Call & response",price:44,detail:"Show card. Double the crowd gain on your next five hits."},
  snacks:{name:"Trail mix",price:8,detail:"Restore 1 stamina to every member from Band & gear."},
  seats:{name:"Seat conversion",price:55,detail:"Add one band slot, up to a six-member lineup."}
};
const STOCK = {gas:["tire","fuel","coffee"],music:["strings","shield","chant"],mart:["snacks","coffee","seats","tire"]};
const CARD_NAMES = { ballad:"Power ballad", shield:"Soundcheck", chant:"Call & response" };
const GENRES = {
  country: {name:"Country",perk:"+$8 at a paid show",drawback:"15 ms tighter timing",fee:8,window:-.015,
    venue:"Honky-tonk matinee",offer:"The house band needs a fill-in before the dancers arrive."},
  folk: {name:"Folk",perk:"+1 personal stamina after a show",drawback:"−0.4 crowd per hit",recovery:1,hit:-.4,
    venue:"Porch session",offer:"A neighborhood song circle is passing the hat for an afternoon set."},
  punk: {name:"Punk",perk:"+0.8 crowd per hit",drawback:"Missed notes cost 1 extra crowd",hit:.8,miss:1,
    venue:"Basement benefit",offer:"The basement promoter has one open slot before the headliner."},
  emo: {name:"Emo",perk:"+1.4 crowd on perfect hits",drawback:"−0.5 crowd on other hits",perfect:1.4,ordinary:-.5,
    venue:"All-ages confessional",offer:"A zine collective wants a band for its midnight release show."},
  rock: {name:"Rock",perk:"25 ms wider timing",drawback:"−1 extra stamina on drives of 7+ hours",window:.025,longDrive:1,
    venue:"Backline showcase",offer:"The club has a wall of amps and an empty slot on tonight’s bill."}
};
const GENRE_IDS=Object.keys(GENRES);
const CREW = [
  ["Kit Vale","Vocals",3,4,5],["Jude Park","Guitar",5,4,2],["Frankie Moon","Bass",3,5,3],
  ["Remy Cruz","Drums",5,4,3],["Ash Reed","Keys",4,5,3],["Jo Ellis","Guitar",4,4,4],["Max Bell","Drums",4,5,3],["Lee Moss","Vocals",3,4,5]
];
const pick = a => a[Math.floor(Math.random()*a.length)];
function shuffled(a){const copy=[...a];for(let i=copy.length-1;i>0;i--){const j=Math.floor(Math.random()*(i+1));[copy[i],copy[j]]=[copy[j],copy[i]];}return copy;}
function musicianIndex(m){return Math.max(0,CREW.findIndex(([name])=>name===m.name));}
function member(i,genre=GENRE_IDS[i%GENRE_IDS.length]){
  const [name,role,talent,stamina,charisma]=CREW[i];
  return {name,role,genre,talent,stamina,maxStamina:stamina,charisma,home:null};
}
function rollFounders(){
  return shuffled(CREW.map((_,i)=>i)).slice(0,3).map(i=>member(i,pick(GENRE_IDS)));
}
function startingCrew(mode,genre,founders){
  return founders.slice(0,mode==="starter"?3:2).map(m=>({...m,genre:mode==="starter"?genre:m.genre}));
}
function startingCards(mode){return mode==="starter"?["ballad","shield","chant"]:["ballad"];}
function chemistry(band){
  const counts=new Map();
  for(const m of band)counts.set(m.genre,(counts.get(m.genre)||0)+1);
  if(band.length>=2 && counts.size===1)
    return {name:"In Sync",detail:"One shared genre. Start each show with +10 crowd.",opening:10,hit:0};
  if(counts.size===2 && [...counts.values()][0]*2===band.length)
    return {name:"Genre Bender",detail:"Two genres, split evenly. Every hit earns +0.6 crowd.",opening:0,hit:.6};
  return {name:"No lineup bonus",detail:"Match everyone’s genre or split the band evenly between two genres to earn a bonus.",opening:0,hit:0};
}
function restoreGenres(r){
  r.mode??="normal";
  if(r.legNumber==null&&r.phase==="won")r.phase="encore";
  r.legNumber??=1;r.contract??="club";r.fans??=0;r.fansAtEntry??=0;
  for(const m of r.crew){
    if(!Object.hasOwn(GENRES,m.genre))m.genre=GENRE_IDS[musicianIndex(m)%GENRE_IDS.length];
  }
  for(const n of r.nodes){
    n.sceneGenre??=GENRE_IDS[n.id%GENRE_IDS.length];
    n.recruitGenre??=GENRE_IDS[n.recruit%GENRE_IDS.length];
  }
}
function makeRoute(country,legNumber=1){
  const layers=routeLayers(country,legNumber), nodes=[];
  const shopBag=shuffled(Object.keys(SHOPS)), eventBag=shuffled(["flat","hitch","merch","seat","lost","hitch","session","scene"]);
  eventBag.splice(Math.floor(Math.random()*2),0,"scene");
  let shops=0,events=0;
  layers.forEach((options,depth)=>{
    const places=shuffled(options).slice(0,2).sort((a,b)=>a[4]-b[4]);
    const side=pick(["shop","event"]);
    const types=shuffled(depth===1?["show",side]:depth%3===0?["event","shop"]:["show",side]);
    places.forEach(([city,region,abbr,x,y],i)=>{
      const type=depth===0?"start":depth===layers.length-1?"final":types[i];
      nodes.push({id:nodes.length,depth,city,region,abbr,x,y,type,
        shop:type==="shop"?shopBag[shops++%shopBag.length]:null,event:type==="event"?eventBag[events++%eventBag.length]:null,
        effect:pick(["Heckler","Sprained knee","House crowd"]),sale:pick([46,62,78]),recruit:Math.floor(Math.random()*CREW.length),
        sceneGenre:pick(GENRE_IDS),recruitGenre:pick(GENRE_IDS),links:[]});
    });
  });
  for(const n of nodes){const next=nodes.filter(m=>m.depth===n.depth+1);n.links=next.map(m=>m.id);}
  for(let depth=2;depth<layers.length-1;depth++){
    const prev=nodes.filter(n=>n.depth===depth-1),next=nodes.filter(n=>n.depth===depth);
    if(prev.length===2 && next.length===2 && Math.random()<.72){const i=Math.floor(Math.random()*2);prev[i].links=[next[i].id];}
  }
  return nodes;
}
function newRun(name,country,vehicle,mode="normal",genre="punk",founders=rollFounders(),contract="club"){
  return {version:1,mode,contract,legNumber:1,fans:0,fansAtEntry:0,name:name.trim().slice(0,32)||"Dead Air Club",country,vehicle,nodes:makeRoute(country),pos:0,path:[0],phase:"map",cash:350,crew:startingCrew(mode,genre,founders),capacity:3,cargo:["snacks"],cards:startingCards(mode),miles:0,shows:0,earnings:0,stockBought:[],result:null,pendingHome:null};
}
function current(r){return r.nodes[r.pos];}
function leg(r,dest){
  const from=current(r),v=VEHICLES[r.vehicle],miles=Math.round(Math.hypot(from.x-dest.x,from.y-dest.y)*(r.country==="CA"?3.45:3.05)/5)*5;
  const hours=miles/v.speed;
  return {miles,hours,cost:Math.max(1,Math.ceil(miles/v.mpg*3.45)-(r.cargo.includes("fuel")?35:0)),fatigue:hours>=7?2:1};
}
function recover(r,amount){r.crew.forEach(m=>m.stamina=Math.min(m.maxStamina,m.stamina+amount));}
function useItem(r,id){const i=r.cargo.indexOf(id);if(i<0||!["snacks","coffee"].includes(id))return false;r.cargo.splice(i,1);recover(r,id==="coffee"?2:1);return true;}
function arrival(r,id){
  if(!canTravel(r,id))return false;
  const dest=r.nodes[id],trip=leg(r,dest);r.cash-=trip.cost;r.miles+=trip.miles;
  const v=r.cargo.indexOf("fuel");if(v>=0)r.cargo.splice(v,1);
  r.crew.forEach(m=>{
    const extra=trip.hours>=7?(GENRES[m.genre].longDrive||0):0;
    m.stamina=Math.max(0,m.stamina-trip.fatigue-extra);
  });
  r.pos=id;r.path.push(id);r.stockBought=[];r.pendingHome=r.crew.find(m=>m.home===id)?.name||null;
  r.phase=r.cash<=0?"lost":r.pendingHome?"homecoming":"stop";r.result=r.cash<=0?{title:"Out of gas money",body:"The last drive emptied the tour fund."}:null;return true;
}
function finishStop(r,title,body){
  r.result={title,body};r.phase=r.cash<=0?"lost":"result";
}
function canBuy(r,id){
  const item=PRODUCTS[id];if(!item||r.cash<item.price||r.stockBought.includes(id))return false;
  if(id==="seats")return r.capacity<6;
  if(id in CARD_NAMES)return !r.cards.includes(id);
  return r.cargo.length<VEHICLES[r.vehicle].trunk && !(id==="strings" && r.cargo.includes(id));
}
function purchase(r,id){
  if(r.phase!=="stop"||!STOCK[current(r).shop]?.includes(id)||!canBuy(r,id))return false;
  r.cash-=PRODUCTS[id].price;r.stockBought.push(id);
  if(id==="seats")r.capacity++;else if(id in CARD_NAMES)r.cards.push(id);else r.cargo.push(id);
  if(r.cash<=0)finishStop(r,"The till is empty","The last purchase took the rest of the fuel money.");return true;
}
function candidate(r){
  const n=current(r);
  for(let j=0;j<CREW.length;j++){
    const m=member((n.recruit+j)%CREW.length,n.recruitGenre);
    if(!r.crew.some(old=>old.name===m.name))return m;
  }
  return null;
}
function sceneOffer(r){
  const genre=current(r).sceneGenre;
  const matches=r.crew.filter(m=>m.genre===genre).length;
  return {pay:matches?40+12*matches:22,fatigue:matches?1:2};
}
function homeNode(r){const next=current(r).links[0];if(next==null)return null;return r.nodes[next].links[0]??next;}
function eventData(r){
  const n=current(r),free=r.crew.length<r.capacity,canSeat=r.capacity<6,guest=candidate(r),home=homeNode(r);
  const invite=guest&&home!=null&&(free||canSeat);
  switch(n.event){
    case "scene":{
      const g=GENRES[n.sceneGenre],offer=sceneOffer(r);
      const lessons=r.crew.flatMap((m,i)=>m.genre===n.sceneGenre?[]:[
        ["lesson-"+i,"Coach "+m.name+" in "+g.name,"$18 · changes genre",r.cash>=18]
      ]);
      return [g.venue,g.offer+" "+g.name+" players bring regulars through the door. You can take the booking or spend the afternoon learning the local style.",[
        ["guest-set","Play the guest slot","+$"+offer.pay+" · −"+offer.fatigue+" stamina each",true],...lessons,["pass-scene","Skip the booking","No cost",true]
      ]];
    }
    case "flat":return ["Flat on the shoulder","The back tire gives out beside a faded mile marker. A tow truck pulls in behind you.",[["spare","Fit a spare tire","Uses 1 spare",r.cargo.includes("tire")],["tow","Call roadside service","−$48",true],["patch","Patch it yourselves","−2 stamina",true]]];
    case "hitch":case "session":return [n.event==="hitch"?"A roadside hitchhiker":"The opening act",guest?guest.name+" plays "+guest.role.toLowerCase()+" and needs a ride to "+(home!=null?r.nodes[home].city:"the next town")+". They’ll play for a seat in the van.":"The local players stop by to trade stories.",[["recruit","Invite them along",free?"Free seat":canSeat?"Add a seat · $45":"Lineup full",Boolean(invite&&(free||r.cash>=45))],["pass","Trade numbers","Keep driving",true]]];
    case "merch":return ["Bootleg merch table","A local record shop offers you a corner of its sidewalk sale. There’s time to sell a few shirts before load-out.",[["sell","Work the table","+$"+n.sale+" · −1 stamina",true],["rest","Rest in the van","+2 stamina",true]]];
    case "seat":return ["The salvage yard","A mechanic has a folding bench that would fit the back of your ride.",[["bench","Install a bench","$35 · +1 seat",r.capacity<6&&r.cash>=35],["rest","Take a breather","+2 stamina",true]]];
    default:return ["Wrong turn","The road ends at a locked service gate. The only way through is a toll road or a long drive back.",[["toll","Take the toll road","−$26",true],["detour","Double back","−2 stamina",true]]];
  }
}
function chooseEvent(r,key){
  if(r.phase!=="stop"||current(r).type!=="event"||!eventData(r)[2].some(c=>c[0]===key&&c[3]))return false;
  let msg="";const drain=n=>r.crew.forEach(m=>m.stamina=Math.max(0,m.stamina-n));
  if(key.startsWith("lesson-")){
    const m=r.crew[Number(key.slice(7))],genre=current(r).sceneGenre;
    r.cash-=18;m.genre=genre;
    finishStop(r,"A new sound",m.name+" spent $18 on a lesson and now plays "+GENRES[genre].name+". "+chemistry(r.crew).name+".");
    return true;
  }
  switch(key){
    case "guest-set":{const offer=sceneOffer(r);r.cash+=offer.pay;r.fans+=8;drain(offer.fatigue);msg="The guest slot paid $"+offer.pay+" and won 8 fans. Each musician spent "+offer.fatigue+" stamina.";break;}
    case "pass-scene":msg="You leave the slot open for the next band.";break;
    case "spare":r.cargo.splice(r.cargo.indexOf("tire"),1);msg="The spare is on. The tour fund stays intact.";break;
    case "tow":r.cash-=48;msg="Roadside service fits a tire for $48.";break;
    case "patch":case "detour":drain(2);msg="It takes the whole afternoon. Everyone loses 2 stamina.";break;
    case "recruit":{const m=candidate(r);if(r.crew.length===r.capacity){r.capacity++;r.cash-=45;}m.home=homeNode(r);r.crew.push(m);msg=m.name+" joins on "+m.role.toLowerCase()+". Their hometown is "+r.nodes[m.home].city+".";break;}
    case "pass":msg="You swap numbers and wish each other luck.";break;
    case "sell":r.cash+=current(r).sale;drain(1);msg="The merch table brings in $"+current(r).sale+". Everyone spends 1 stamina.";break;
    case "rest":recover(r,2);msg="Everyone recovers 2 stamina.";break;
    case "bench":r.cash-=35;r.capacity++;msg="For $35, the mechanic raises your lineup limit to "+r.capacity+".";break;
    case "toll":r.cash-=26;msg="The shortcut costs $26. You make load-in on time.";break;
  }
  finishStop(r,"Back on the bill",msg);return true;
}
function hometown(r,keep){
  if(r.phase!=="homecoming"||(keep&&r.cash<40))return false;
  const m=r.crew.find(m=>m.name===r.pendingHome);if(keep){r.cash-=40;m.home=null;}else{r.crew=r.crew.filter(b=>b!==m);}
  r.pendingHome=r.crew.find(m=>m.home===r.pos)?.name||null;r.phase=r.pendingHome?"homecoming":"stop";
  if(r.cash<=0)finishStop(r,"The tour fund ran dry","The retention bonus took your remaining cash.");
  if(!r.crew.length){r.phase="lost";r.result={title:"Last member home",body:"Your last musician stayed home. The tour is over."};}
  return true;
}
function showTargets(r){
  return current(r).type==="final"&&r.phase!=="warmup"?bookingTerms(r.contract,r.legNumber):{crowd:35,accuracy:30};
}
function settleShow(r,score,hits,total){
  const warmup=r.phase==="warmup",final=!warmup&&current(r).type==="final";
  if(!warmup&&(r.phase!=="stop"||!["final","show"].includes(current(r).type)))return;
  const target=showTargets(r),good=score>=target.crowd&&hits>=Math.ceil(total*target.accuracy/100);
  const charisma=r.crew.reduce((s,m)=>s+m.charisma,0);
  const genreFee=r.crew.reduce((sum,m)=>sum+(GENRES[m.genre].fee||0),0);
  const base=warmup?35+score*.35:65+score*.8+charisma*2;
  const pay=good?Math.round(base)+genreFee:-30;
  r.cash+=pay;r.shows++;r.earnings+=Math.max(0,pay);
  let body=good?"The room stayed with you. The door paid $"+pay+".":"A thin crowd leaves early. Venue costs take $30.";
  if(good&&genreFee)body+=" That includes $"+genreFee+" in country tips.";
  if(good){
    const fans=Math.round(8+16*hits/total+score*.1);
    r.fans+=fans;body+=" You won "+fans+" fans.";
  }
  if(!good&&r.crew.length>1){const m=[...r.crew].sort((a,b)=>a.stamina-b.stamina)[0];r.crew.splice(r.crew.indexOf(m),1);body+=" "+m.name+" leaves the band after load-out.";}
  for(const m of r.crew)m.stamina=Math.min(m.maxStamina,m.stamina+(good?2:1)+(GENRES[m.genre].recovery||0));
  finishStop(r,good?"That was a show.":"Rough set",body+" You hit "+hits+" of "+total+" notes.");
  if(final){
    r.phase=good&&r.cash>0?"encore":"lost";
    if(r.phase==="encore"){
      const reward=bookingTerms(r.contract,r.legNumber).reward;
      r.cash+=reward;r.earnings+=reward;r.result.body+=" The promoter paid your $"+reward+" headliner bonus.";
    }
  }
}

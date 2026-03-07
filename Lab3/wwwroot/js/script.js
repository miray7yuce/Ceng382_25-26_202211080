document.addEventListener("DOMContentLoaded", () => {

/* ---------------- IMAGE TOGGLE ---------------- */

const img = document.getElementById("toggleImage");
const btn = document.getElementById("changeBtn");

let current = 1;

if(btn){
btn.addEventListener("click", () => {
img.src = current === 1 ? "/images/img2.jpg" : "/images/img1.jpg";
current = current === 1 ? 2 : 1;
});
}

/* ---------------- TABLE SHUFFLE ---------------- */

const tableBody = document.querySelector(".dataTable tbody");
const sortBtn = document.getElementById("sortBtn");

if (tableBody) shuffleTable();

if (sortBtn){
sortBtn.addEventListener("click", () => {
sortTableByGrade();
});
}

function shuffleTable(){

const rows = Array.from(tableBody.querySelectorAll("tr"));

rows.sort(()=>Math.random()-0.5);

rows.forEach(row=>tableBody.appendChild(row));

}

function sortTableByGrade(){

const rows = Array.from(tableBody.querySelectorAll("tr"));

rows.sort((a,b)=>{

const gradeA = a.children[4].textContent.trim();
const gradeB = b.children[4].textContent.trim();

return gradeA.localeCompare(gradeB);

});

rows.forEach(row=>tableBody.appendChild(row));

}

/* ---------------- TEXT TOGGLE ---------------- */

const textBtn = document.getElementById("textBtn");
const mainText = document.getElementById("mainText");
const badgeContainer = document.getElementById("badgeContainer");

let textToggle=false;

if(textBtn){

textBtn.addEventListener("click",()=>{

if(!textToggle){

mainText.innerHTML=`Butona basarak metni değiştirdiniz. Eski metni geri istiyorsanız tekrar basın.`

badgeContainer.innerHTML=`
<span class="badge">JS DOM</span>
<span class="badge">Event Listener</span>
<span class="badge">Toggle</span>
<span class="badge">Dynamic Content</span>
`

textToggle=true

}else{

mainText.innerHTML=`Bu örnekte <strong>üst menü</strong>, <strong>yan menü</strong> ve ortada <strong>3x5 tablo</strong> bulunuyor.`

badgeContainer.innerHTML=`
<span class="badge">HTML Semantik</span>
<span class="badge">Flexbox</span>
<span class="badge">Tablo</span>
<span class="badge">Hover</span>
`

textToggle=false

}

})

}

/* ---------------- DRAGON CURSOR ---------------- */

const screen = document.getElementById("screen");

if(!screen) return;

const xmlns="http://www.w3.org/2000/svg"
const xlinkns="http://www.w3.org/1999/xlink"

let width=window.innerWidth
let height=window.innerHeight

const pointer={x:width/2,y:height/2}

window.addEventListener("pointermove",(e)=>{

const rect=screen.parentElement.getBoundingClientRect()

pointer.x=e.clientX-rect.left
pointer.y=e.clientY-rect.top

})

const N=40
const elems=[]

for(let i=0;i<N;i++){
elems[i]={use:null,x:width/2,y:height/2}
}

function prepend(use,i){

const elem=document.createElementNS(xmlns,"use")

elems[i].use=elem

elem.setAttributeNS(xlinkns,"href","#"+use)

screen.prepend(elem)

}

for(let i=1;i<N;i++){

if(i===1) prepend("Cabeza",i)
else prepend("Espina",i)

}

function run(){

requestAnimationFrame(run)

let e=elems[0]

e.x+=(pointer.x-e.x)/10
e.y+=(pointer.y-e.y)/10

for(let i=1;i<N;i++){

let e=elems[i]
let ep=elems[i-1]

const a=Math.atan2(e.y-ep.y,e.x-ep.x)

e.x+=(ep.x-e.x)/4
e.y+=(ep.y-e.y)/4

const s=(162+4*(1-i))/50

e.use.setAttributeNS(null,"transform",
`translate(${(ep.x+e.x)/2},${(ep.y+e.y)/2})
rotate(${(180/Math.PI)*a})
scale(${s},${s})`
)

}

}

run()

})
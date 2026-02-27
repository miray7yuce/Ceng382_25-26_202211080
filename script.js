const img = document.getElementById("toggleImage");
const btn = document.getElementById("changeBtn");

let current = 1;

btn.addEventListener("click", function () {
  if (current === 1) {
    img.src = "img2.jpg";
    current = 2;
  } else {
    img.src = "img1.jpg";
    current = 1;
  }
});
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

const tableBody = document.querySelector(".dataTable tbody");
const sortBtn = document.getElementById("sortBtn");

document.addEventListener("DOMContentLoaded", () => {
  shuffleTable();
});

sortBtn.addEventListener("click", () => {
  sortTableByGrade();
});


function shuffleTable() {
  const rows = Array.from(tableBody.querySelectorAll("tr"));

  rows.sort(() => Math.random() - 0.5);

  rows.forEach(row => tableBody.appendChild(row));
}


function sortTableByGrade() {
  const rows = Array.from(tableBody.querySelectorAll("tr"));

  rows.sort((a, b) => {
    const gradeA = a.children[4].textContent.trim();
    const gradeB = b.children[4].textContent.trim();
    return gradeA.localeCompare(gradeB);
  });

  rows.forEach(row => tableBody.appendChild(row));
}
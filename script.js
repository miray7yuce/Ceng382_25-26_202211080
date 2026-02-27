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

const textBtn = document.getElementById("textBtn");
const mainText = document.getElementById("mainText");
const badgeContainer = document.getElementById("badgeContainer");

let textToggle = false;

textBtn.addEventListener("click", () => {
  if (!textToggle) {
    mainText.innerHTML = `
      Butona basarak metni değiştirdiniz. Eski metni geri istiyorsanız tekrar basın.
    `;
    badgeContainer.innerHTML = `
      <span class="badge">JS DOM</span>
      <span class="badge">Event Listener</span>
      <span class="badge">Toggle</span>
      <span class="badge">Dynamic Content</span>
    `;
    textToggle = true;
  } else {
    mainText.innerHTML = `
      Bu örnekte <strong>üst menü</strong>, <strong>yan menü</strong> ve ortada
      <strong>3x5 tablo</strong> bulunuyor. Öğrenciler için sınıfta “kutu modeli, padding,
      margin, border, hover, active” gibi konuları göstermek için ideal.
    `;
    badgeContainer.innerHTML = `
      <span class="badge">HTML Semantik</span>
      <span class="badge">Flexbox</span>
      <span class="badge">Tablo</span>
      <span class="badge">Hover</span>
    `;
    textToggle = false;
  }
});
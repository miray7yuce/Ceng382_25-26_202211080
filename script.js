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
        mainText.innerHTML = `Butona basarak metni değiştirdiniz. Eski metni geri istiyorsanız tekrar basın.`;
        badgeContainer.innerHTML = `
            <span class="badge">JS DOM</span>
            <span class="badge">Event Listener</span>
            <span class="badge">Toggle</span>
            <span class="badge">Dynamic Content</span>
        `;
        textToggle = true;
    } else {
        mainText.innerHTML = `Bu örnekte <strong>üst menü</strong>, <strong>yan menü</strong> ve ortada <strong>3x5 tablo</strong> bulunuyor. Öğrenciler için sınıfta "kutu modeli, padding, margin, border, hover, active" gibi konuları göstermek için ideal.`;
        badgeContainer.innerHTML = `
            <span class="badge">HTML Semantik</span>
            <span class="badge">Flexbox</span>
            <span class="badge">Tablo</span>
            <span class="badge">Hover</span>
        `;
        textToggle = false;
    }
});

"use strict";

const screen = document.getElementById("dragonScreen");
const xmlns = "http://www.w3.org/2000/svg";
const xlinkns = "http://www.w3.org/1999/xlink";
const pointer = { x: 0, y: 0 };
let width, height;
let rad = 0;

window.addEventListener("load", () => {
    if (screen) {
        resize();
        initDragon();
    }
}, false);

window.addEventListener("pointermove", (e) => {
    if (screen) {
        const rect = screen.getBoundingClientRect();
        pointer.x = e.clientX - rect.left;
        pointer.y = e.clientY - rect.top;
        rad = 0;
    }
}, false);

window.addEventListener("resize", () => {
    if (screen) {
        resize();
    }
}, false);

function resize() {
    const rect = screen.getBoundingClientRect();
    width = rect.width;
    height = rect.height;
    screen.width = width;
    screen.height = height;
}

function initDragon() {
    const ctx = screen.getContext("2d");
    const segments = 40;
    const segmentLength = 15;
    const tailWidth = 8;
    const headRadius = 12;
    let dragonBody = [];

    for (let i = 0; i < segments; i++) {
        dragonBody.push({ x: width / 2, y: height / 2, vx: 0, vy: 0 });
    }

    let hue = 0;

    function animate() {
        ctx.fillStyle = "#000000";
        ctx.fillRect(0, 0, width, height);

        const head = dragonBody[0];
        const dx = pointer.x - head.x;
        const dy = pointer.y - head.y;
        const distance = Math.sqrt(dx * dx + dy * dy);

        if (distance > 1) {
            const speed = Math.min(distance * 0.1, 10);
            head.vx = (dx / distance) * speed;
            head.vy = (dy / distance) * speed;
        } else {
            head.vx *= 0.9;
            head.vy *= 0.9;
        }

        head.x += head.vx;
        head.y += head.vy;

        for (let i = 1; i < segments; i++) {
            const segment = dragonBody[i];
            const prevSegment = dragonBody[i - 1];
            const dx = prevSegment.x - segment.x;
            const dy = prevSegment.y - segment.y;
            const distance = Math.sqrt(dx * dx + dy * dy);

            if (distance > segmentLength) {
                const angle = Math.atan2(dy, dx);
                segment.x = prevSegment.x - Math.cos(angle) * segmentLength;
                segment.y = prevSegment.y - Math.sin(angle) * segmentLength;
            }
        }

        hue = (hue + 1) % 360;

        for (let i = segments - 1; i > 0; i--) {
            const segment = dragonBody[i];
            const nextSegment = dragonBody[i - 1];
            const widthRatio = i / segments;
            const currentWidth = tailWidth * widthRatio + 2;
            const segmentHue = (hue + i * 5) % 360;

            const gradient = ctx.createLinearGradient(segment.x, segment.y, nextSegment.x, nextSegment.y);
            gradient.addColorStop(0, `hsl(${segmentHue}, 70%, 80%)`);
            gradient.addColorStop(1, `hsl(${segmentHue + 30}, 70%, 90%)`);

            ctx.strokeStyle = gradient;
            ctx.lineWidth = currentWidth;
            ctx.lineCap = "round";
            ctx.lineJoin = "round";
            ctx.shadowBlur = 15;
            ctx.shadowColor = `hsl(${segmentHue}, 100%, 60%)`;

            ctx.beginPath();
            ctx.moveTo(segment.x, segment.y);
            ctx.lineTo(nextSegment.x, nextSegment.y);
            ctx.stroke();
        }

        const headSegment = dragonBody[0];
        ctx.shadowBlur = 25;
        ctx.shadowColor = `hsl(${hue}, 100%, 70%)`;

        const headGradient = ctx.createRadialGradient(
            headSegment.x, headSegment.y, 0,
            headSegment.x, headSegment.y, headRadius
        );

        headGradient.addColorStop(0, `hsl(${hue}, 80%, 95%)`);
        headGradient.addColorStop(0.7, `hsl(${hue + 30}, 70%, 85%)`);
        headGradient.addColorStop(1, `hsl(${hue + 60}, 60%, 75%)`);

        ctx.fillStyle = headGradient;
        ctx.beginPath();
        ctx.arc(headSegment.x, headSegment.y, headRadius, 0, Math.PI * 2);
        ctx.fill();

        const eyeOffset = 4;
        const eyeRadius = 2;

        ctx.shadowBlur = 5;
        ctx.shadowColor = "#ff0000";
        ctx.fillStyle = "#ff3333";

        ctx.beginPath();
        ctx.arc(headSegment.x - eyeOffset, headSegment.y - eyeOffset, eyeRadius, 0, Math.PI * 2);
        ctx.fill();

        ctx.beginPath();
        ctx.arc(headSegment.x + eyeOffset, headSegment.y - eyeOffset, eyeRadius, 0, Math.PI * 2);
        ctx.fill();

        ctx.shadowBlur = 0;

        drawSpiralEffects(ctx, headSegment.x, headSegment.y, hue);
        requestAnimationFrame(animate);
    }

    animate();
}

function drawSpiralEffects(ctx, centerX, centerY, hue) {
    const spirals = 3;
    const spiralRadius = 80;
    const time = Date.now() * 0.001;

    for (let s = 0; s < spirals; s++) {
        const spiralAngle = (time + s * (Math.PI * 2 / spirals)) % (Math.PI * 2);
        const spiralX = centerX + Math.cos(spiralAngle) * spiralRadius;
        const spiralY = centerY + Math.sin(spiralAngle) * spiralRadius;

        ctx.strokeStyle = `hsla(${(hue + s * 60) % 360}, 60%, 70%, 0.3)`;
        ctx.lineWidth = 1.5;
        ctx.shadowBlur = 8;
        ctx.shadowColor = `hsl(${(hue + s * 60) % 360}, 80%, 60%)`;
        ctx.beginPath();

        for (let i = 0; i < 20; i++) {
            const angle = spiralAngle + i * 0.3;
            const radius = spiralRadius - i * 3;
            const x = centerX + Math.cos(angle) * radius;
            const y = centerY + Math.sin(angle) * radius;

            if (i === 0) {
                ctx.moveTo(x, y);
            } else {
                ctx.lineTo(x, y);
            }
        }

        ctx.stroke();
    }

    ctx.shadowBlur = 0;
}
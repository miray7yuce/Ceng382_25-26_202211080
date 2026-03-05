"use strict";

const canvas = document.getElementById("dragonScreen");
const ctx = canvas.getContext("2d");

let width, height;

const pointer = { x: 0, y: 0 };

const segments = 60;
const segmentLength = 12;

let body = [];

function resize() {

  const rect = canvas.getBoundingClientRect();

  width = rect.width;
  height = rect.height;

  canvas.width = width;
  canvas.height = height;
}

window.addEventListener("resize", resize);

window.addEventListener("pointermove", e => {

  const rect = canvas.getBoundingClientRect();

  pointer.x = e.clientX - rect.left;
  pointer.y = e.clientY - rect.top;

});

function init() {

  resize();

  for (let i = 0; i < segments; i++) {

    body.push({
      x: width / 2,
      y: height / 2
    });

  }

  animate();
}

function updateBody() {

  const head = body[0];

  head.x += (pointer.x - head.x) * 0.25;
  head.y += (pointer.y - head.y) * 0.25;

  for (let i = 1; i < segments; i++) {

    const prev = body[i - 1];
    const seg = body[i];

    const dx = prev.x - seg.x;
    const dy = prev.y - seg.y;

    const angle = Math.atan2(dy, dx);

    seg.x = prev.x - Math.cos(angle) * segmentLength;
    seg.y = prev.y - Math.sin(angle) * segmentLength;
  }
}

function drawBody() {

  ctx.lineCap = "round";

  for (let i = segments - 1; i > 0; i--) {

    const p1 = body[i];
    const p2 = body[i - 1];

    const t = i / segments;

    ctx.lineWidth = 20 * t;

    const grad = ctx.createLinearGradient(p1.x, p1.y, p2.x, p2.y);

    const hue = 50 + (1 - t) * 250;

    grad.addColorStop(0, `hsl(${hue},100%,60%)`);
    grad.addColorStop(1, `hsl(${hue + 30},100%,70%)`);

    ctx.strokeStyle = grad;

    ctx.shadowBlur = 20;
    ctx.shadowColor = `hsl(${hue},100%,60%)`;

    ctx.beginPath();
    ctx.moveTo(p1.x, p1.y);
    ctx.lineTo(p2.x, p2.y);
    ctx.stroke();
  }
}

function drawTicks() {

  ctx.strokeStyle = "white";
  ctx.lineWidth = 2;
  ctx.shadowBlur = 0;

  for (let i = 6; i < segments - 4; i += 2) {

    const p = body[i];
    const prev = body[i - 1];

    const angle = Math.atan2(prev.y - p.y, prev.x - p.x);

    const len = 8;

    const x = p.x + Math.cos(angle + Math.PI / 2) * len;
    const y = p.y + Math.sin(angle + Math.PI / 2) * len;

    ctx.beginPath();
    ctx.moveTo(p.x, p.y);
    ctx.lineTo(x, y);
    ctx.stroke();
  }
}

function drawHead() {

  const head = body[0];

  const r = 15;

  const grad = ctx.createRadialGradient(
    head.x,
    head.y,
    0,
    head.x,
    head.y,
    r
  );

  grad.addColorStop(0, "#fff");
  grad.addColorStop(1, "#ffd400");

  ctx.shadowBlur = 30;
  ctx.shadowColor = "#ffd400";

  ctx.fillStyle = grad;

  ctx.beginPath();
  ctx.arc(head.x, head.y, r, 0, Math.PI * 2);
  ctx.fill();
}

function drawSpiral() {

  const head = body[0];

  ctx.lineWidth = 2;

  for (let s = 0; s < 3; s++) {

    ctx.strokeStyle = `hsla(${200 + s * 40},80%,70%,0.6)`;

    ctx.beginPath();

    for (let i = 0; i < 40; i++) {

      const a = i * 0.3 + Date.now() * 0.002;

      const r = i * 3;

      const x = head.x + Math.cos(a) * r;
      const y = head.y + Math.sin(a) * r;

      if (i === 0) ctx.moveTo(x, y);
      else ctx.lineTo(x, y);
    }

    ctx.stroke();
  }
}

function animate() {

  ctx.fillStyle = "#000";
  ctx.fillRect(0, 0, width, height);

  updateBody();

  drawBody();
  drawTicks();
  drawHead();
  drawSpiral();

  requestAnimationFrame(animate);
}

init();
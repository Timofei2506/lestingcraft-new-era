/* ==========================================================================
   model.js — воксельная модель игрока (как в Minecraft), без библиотек.
   Скин 64×64 стандартной раскладки рисуется на canvas через точное
   аффинное отображение граней (ортографическая проекция => грань = параллелограмм).
   ========================================================================== */
(function (global) {
  'use strict';

  // --- раскладка скина 64x64: [x, y, w, h] ---
  const UV = {
    head: {
      top:    [8, 0, 8, 8],  bottom: [16, 0, 8, 8], right: [0, 8, 8, 8],
      front:  [8, 8, 8, 8],  left:   [16, 8, 8, 8], back:  [24, 8, 8, 8]
    },
    body: {
      top:    [20, 16, 8, 4], bottom: [28, 16, 8, 4], right: [16, 20, 4, 12],
      front:  [20, 20, 8, 12], left:  [28, 20, 4, 12], back: [32, 20, 8, 12]
    },
    armRight: {
      top:    [44, 16, 4, 4], bottom: [48, 16, 4, 4], right: [40, 20, 4, 12],
      front:  [44, 20, 4, 12], left:  [48, 20, 4, 12], back: [52, 20, 4, 12]
    },
    legRight: {
      top:    [4, 16, 4, 4], bottom: [8, 16, 4, 4], right: [0, 20, 4, 12],
      front:  [4, 20, 4, 12], left:  [8, 20, 4, 12], back: [12, 20, 4, 12]
    },
    armLeft: {
      top:    [36, 48, 4, 4], bottom: [40, 48, 4, 4], right: [32, 52, 4, 12],
      front:  [36, 52, 4, 12], left:  [40, 52, 4, 12], back: [44, 52, 4, 12]
    },
    legLeft: {
      top:    [20, 48, 4, 4], bottom: [24, 48, 4, 4], right: [16, 52, 4, 12],
      front:  [20, 52, 4, 12], left:  [24, 52, 4, 12], back: [28, 52, 4, 12]
    }
  };

  const SHADE = { front: 1.0, back: 0.66, right: 0.82, left: 0.74, top: 1.14, bottom: 0.5 };

  function slice(skin, r) {
    const [x, y, w, h] = r;
    const c = document.createElement('canvas');
    c.width = w; c.height = h;
    const g = c.getContext('2d');
    g.imageSmoothingEnabled = false;
    g.drawImage(skin, x, y, w, h, 0, 0, w, h);
    return c;
  }

  // грани бокса: порядок точек A(u0,v0) B(u1,v0) C(u1,v1) D(u0,v1)
  function facesFor(box, uvs) {
    const { x0, x1, y0, y1, z0, z1 } = box;
    return [
      { n: [0, 0, 1],  pts: [[x0, y1, z1], [x1, y1, z1], [x1, y0, z1], [x0, y0, z1]], uv: uvs.front,  k: 'front' },
      { n: [0, 0, -1], pts: [[x1, y1, z0], [x0, y1, z0], [x0, y0, z0], [x1, y0, z0]], uv: uvs.back,   k: 'back' },
      { n: [1, 0, 0],  pts: [[x1, y1, z1], [x1, y1, z0], [x1, y0, z0], [x1, y0, z1]], uv: uvs.right,  k: 'right' },
      { n: [-1, 0, 0], pts: [[x0, y1, z0], [x0, y1, z1], [x0, y0, z1], [x0, y0, z0]], uv: uvs.left,   k: 'left' },
      { n: [0, 1, 0],  pts: [[x0, y1, z0], [x1, y1, z0], [x1, y1, z1], [x0, y1, z1]], uv: uvs.top,    k: 'top' },
      { n: [0, -1, 0], pts: [[x0, y0, z1], [x1, y0, z1], [x1, y0, z0], [x0, y0, z0]], uv: uvs.bottom, k: 'bottom' }
    ];
  }

  function PlayerModel(canvas, skinImg, options) {
    const o = Object.assign({ scale: 8.2, ambient: 1, shadow: true, autoRotate: 0.5 }, options || {});
    const ctx = canvas.getContext('2d');
    const faces = {};
    for (const k in UV) {
      faces[k] = {};
      for (const f in UV[k]) faces[k][f] = slice(skinImg, UV[k][f]);
    }

    const boxes = [
      { id: 'head',  uvKey: 'head', uvs: UV.head,  box: { x0: -4, x1: 4, y0: 24, y1: 32, z0: -4, z1: 4 }, pivot: [0, 24, 0],  limb: 'head' },
      { id: 'body',  uvKey: 'body', uvs: UV.body,  box: { x0: -4, x1: 4, y0: 12, y1: 24, z0: -2, z1: 2 }, pivot: [0, 12, 0],  limb: null },
      { id: 'armR',  uvKey: 'armRight', uvs: UV.armRight, box: { x0: -8, x1: -4, y0: 12, y1: 24, z0: -2, z1: 2 }, pivot: [-6, 24, 0], limb: 'armR' },
      { id: 'armL',  uvKey: 'armLeft', uvs: UV.armLeft,  box: { x0: 4, x1: 8, y0: 12, y1: 24, z0: -2, z1: 2 }, pivot: [6, 24, 0],  limb: 'armL' },
      { id: 'legR',  uvKey: 'legRight', uvs: UV.legRight, box: { x0: -4, x1: 0, y0: 0, y1: 12, z0: -2, z1: 2 }, pivot: [-2, 12, 0], limb: 'legR' },
      { id: 'legL',  uvKey: 'legLeft', uvs: UV.legLeft,  box: { x0: 0, x1: 4, y0: 0, y1: 12, z0: -2, z1: 2 }, pivot: [2, 12, 0],  limb: 'legL' }
    ];

    let yaw = -0.5, pitch = 0.16, targetYaw = -0.5;
    let dragging = false, lastX = 0, lastY = 0, vel = 0;
    let raf = null, t0 = performance.now(), disposed = false;
    const dpr = Math.min(2, window.devicePixelRatio || 1);

    function rotY(p, a) {
      const c = Math.cos(a), s = Math.sin(a);
      return [p[0] * c + p[2] * s, p[1], -p[0] * s + p[2] * c];
    }
    function rotX(p, a) {
      const c = Math.cos(a), s = Math.sin(a);
      return [p[0], p[1] * c - p[2] * s, p[1] * s + p[2] * c];
    }
    function rotAbout(p, pivot, a) {
      const q = [p[0] - pivot[0], p[1] - pivot[1], p[2] - pivot[2]];
      const r = rotX(q, -a);
      return [r[0] + pivot[0], r[1] + pivot[1], r[2] + pivot[2]];
    }

    function draw(time) {
      if (disposed) return;
      const w = canvas.clientWidth || 220, h = canvas.clientHeight || 260;
      if (canvas.width !== Math.round(w * dpr) || canvas.height !== Math.round(h * dpr)) {
        canvas.width = Math.round(w * dpr); canvas.height = Math.round(h * dpr);
      }
      ctx.setTransform(dpr, 0, 0, dpr, 0, 0);
      ctx.clearRect(0, 0, w, h);

      const t = (time - t0) / 1000;
      if (!dragging) {
        targetYaw += vel * 0.06;
        vel *= 0.94;
        targetYaw += o.autoRotate * 0.012;
      }
      yaw += (targetYaw - yaw) * 0.18;

      const scale = Math.min(o.scale, (h - 14) / 34);
      const cx = w / 2, cy = h / 2 + 16 * scale;

      // пол/тень
      if (o.shadow) {
        const g = ctx.createRadialGradient(cx, cy + 0.4 * scale, 2, cx, cy + 0.4 * scale, 11 * scale);
        g.addColorStop(0, 'rgba(0,0,0,.55)');
        g.addColorStop(1, 'rgba(0,0,0,0)');
        ctx.save();
        ctx.scale(1, 0.34);
        ctx.fillStyle = g;
        ctx.beginPath();
        ctx.arc(cx, (cy + 0.4 * scale) / 0.34, 11 * scale, 0, Math.PI * 2);
        ctx.fill();
        ctx.restore();
      }

      const swing = Math.sin(t * 1.6) * 0.20;
      const breathe = Math.sin(t * 1.1) * 0.6;
      const limbs = {
        head: Math.sin(t * 0.55) * 0.10,
        armR: swing * 0.8 + 0.04,
        armL: -swing * 0.8 - 0.04,
        legR: -swing,
        legL: swing
      };

      const list = [];
      for (const b of boxes) {
        const ang = b.limb ? limbs[b.limb] : 0;
        const yOff = b.id === 'body' || b.id === 'head' ? breathe * 0 : 0;
        for (const f of facesFor(b.box, b.uvs)) {
          const pts3 = f.pts.map(p => {
            let q = [p[0], p[1] + yOff, p[2]];
            if (ang) q = rotAbout(q, b.pivot, ang);
            return q;
          });
          const pts = pts3.map(p => rotX(rotY(p, yaw), pitch));
          const n2 = rotX(rotY(f.n, yaw), pitch);
          if (n2[2] <= 0.02) continue;                    // отсечение задних граней
          const depth = pts.reduce((s, p) => s + p[2], 0) / 4;
          list.push({ pts, depth, face: f, shade: SHADE[f.k], img: faces[b.uvKey][f.k] });
        }
      }
      list.sort((a, b) => a.depth - b.depth);

      for (const item of list) {
        const P = item.pts.map(p => [cx + p[0] * scale, cy - p[1] * scale]);
        const [A, B, , D] = P;
        const img = item.img;
        const iw = img.width, ih = img.height;
        // аффинное отображение (u,v) -> P
        const m11 = (B[0] - A[0]) / iw, m12 = (B[1] - A[1]) / iw;
        const m21 = (D[0] - A[0]) / ih, m22 = (D[1] - A[1]) / ih;
        ctx.save();
        ctx.setTransform(dpr * m11, dpr * m12, dpr * m21, dpr * m22, dpr * A[0], dpr * A[1]);
        ctx.imageSmoothingEnabled = false;
        ctx.drawImage(img, 0, 0);
        ctx.restore();

        // освещение
        const s = item.shade * o.ambient;
        if (s < 1) {
          ctx.save();
          ctx.beginPath();
          ctx.moveTo(P[0][0], P[0][1]); ctx.lineTo(P[1][0], P[1][1]);
          ctx.lineTo(P[2][0], P[2][1]); ctx.lineTo(P[3][0], P[3][1]);
          ctx.closePath();
          ctx.fillStyle = 'rgba(6,4,6,' + (1 - s).toFixed(3) + ')';
          ctx.fill();
          ctx.restore();
        } else if (s > 1) {
          ctx.save();
          ctx.beginPath();
          ctx.moveTo(P[0][0], P[0][1]); ctx.lineTo(P[1][0], P[1][1]);
          ctx.lineTo(P[2][0], P[2][1]); ctx.lineTo(P[3][0], P[3][1]);
          ctx.closePath();
          ctx.fillStyle = 'rgba(255,214,170,' + ((s - 1) * 0.55).toFixed(3) + ')';
          ctx.fill();
          ctx.restore();
        }
      }

      raf = requestAnimationFrame(draw);
    }

    // --- управление мышью ---
    canvas.addEventListener('pointerdown', e => {
      dragging = true; lastX = e.clientX; lastY = e.clientY; vel = 0;
      canvas.classList.add('dragging');
      canvas.setPointerCapture(e.pointerId);
    });
    canvas.addEventListener('pointermove', e => {
      if (!dragging) return;
      const dx = e.clientX - lastX;
      targetYaw += dx * 0.012;
      vel = dx * 0.35;
      lastX = e.clientX; lastY = e.clientY;
    });
    const stop = () => { dragging = false; canvas.classList.remove('dragging'); };
    canvas.addEventListener('pointerup', stop);
    canvas.addEventListener('pointercancel', stop);
    canvas.addEventListener('pointerleave', () => { if (dragging) stop(); });

    raf = requestAnimationFrame(draw);

    return {
      dispose() { disposed = true; cancelAnimationFrame(raf); },
      setYaw(a) { targetYaw = a; },
      get yaw() { return yaw; }
    };
  }

  global.PlayerModel = PlayerModel;
})(window);

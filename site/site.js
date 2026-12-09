// Quantos website: three small interactions. Everything works without this file; it only adds life.
(() => {
  const reduce = matchMedia('(prefers-reduced-motion: reduce)');

  // 1. Hero demo: ticking a task rewrites the Markdown line, like the app does.
  document.querySelectorAll('.rendered input[data-task]').forEach((box) => {
    box.addEventListener('change', () => {
      const line = document.querySelector(`.source [data-src="${box.dataset.task}"]`);
      if (!line) return;
      line.querySelector('.box').textContent = box.checked ? '[x]' : '[ ]';
      line.classList.remove('flash');
      if (!reduce.matches) { void line.offsetWidth; line.classList.add('flash'); }
    });
  });

  // 2. Quick add: parse a task line the way Quantos does, live.
  const input = document.getElementById('qa-input');
  const out = document.querySelector('.qa-out');
  const days = { mon: 'Monday', tue: 'Tuesday', wed: 'Wednesday', thu: 'Thursday', fri: 'Friday', sat: 'Saturday', sun: 'Sunday', today: 'Today', tomorrow: 'Tomorrow' };
  const pri = { 1: ['Priority 1', '#e5484d'], 2: ['Priority 2', '#e0891e'], 3: ['Priority 3', '#38a169'], 4: ['Priority 4', '#4f8ddb'] };
  const chip = (text, cls = '', style = '') => {
    const s = document.createElement('span');
    s.className = 'c ' + cls; s.textContent = text; if (style) s.setAttribute('style', style);
    return s;
  };
  function parse() {
    let text = ' ' + input.value + ' ';
    const chips = [];
    text = text.replace(/\severy\s+((\d+)\s+)?(day|weekday|week|month|year)s?(?=\s)/i, (_, __, n, unit) => {
      chips.push(chip(n ? `Every ${n} ${unit}s` : `Every ${unit}`)); return ' ';
    });
    text = text.replace(/\s(due:|@|plan:)(\S+)/gi, (_, k, v) => {
      const d = days[v.toLowerCase()] || v;
      chips.push(chip(k.toLowerCase() === 'due:' ? `Due ${d}` : `Planned ${d}`)); return ' ';
    });
    text = text.replace(/\s!([1-4])(?=\s)/g, (_, n) => { chips.push(chip(pri[n][0], 'pri', `--p:${pri[n][1]}`)); return ' '; });
    text = text.replace(/\s~(\d+)(m|h)(?=\s)/gi, (_, n, u) => { chips.push(chip(`${n} ${u.toLowerCase() === 'h' ? 'hr' : 'min'}`)); return ' '; });
    text = text.replace(/\s#([\w-]+)/g, (_, t) => { chips.push(chip('#' + t)); return ' '; });
    text = text.replace(/\s\+([\w-]+)/g, (_, p) => { chips.push(chip('Project: ' + p)); return ' '; });
    const title = text.replace(/\s+/g, ' ').trim();
    const t = document.createElement('span');
    t.className = 't'; t.textContent = title || 'Type a task…';
    out.replaceChildren(t, ...chips);
  }
  if (input && out) { input.addEventListener('input', parse); parse(); }

  // 3. Feature index follows the reader.
  const links = [...document.querySelectorAll('.tree a')];
  const map = new Map(links.map((a) => [a.getAttribute('href').slice(1), a]));
  const seen = new IntersectionObserver((entries) => {
    entries.forEach((e) => {
      if (!e.isIntersecting) return;
      links.forEach((a) => a.removeAttribute('aria-current'));
      map.get(e.target.id)?.setAttribute('aria-current', 'true');
    });
  }, { rootMargin: '-40% 0px -55% 0px' });
  map.forEach((_, id) => { const el = document.getElementById(id); if (el) seen.observe(el); });

  // 4. Devices hub: pointing at a device lights its connection to the vault.
  const svg = document.querySelector('.hub svg');
  const pulse = svg?.querySelector('.pulse');
  let anim;
  function light(key, quiet) {
    svg.querySelectorAll('.on').forEach((n) => n.classList.remove('on'));
    document.querySelectorAll('.ew-list li').forEach((li) => li.classList.toggle('on', li.dataset.hub === key));
    anim?.cancel();
    if (!key) return;
    const spoke = svg.querySelector('#s-' + key);
    spoke.classList.add('on');
    svg.querySelector(`[data-node="${key}"]`).classList.add('on');
    if (!quiet && !reduce.matches && pulse && CSS.supports('offset-path', 'path("M0 0")')) {
      pulse.style.offsetPath = `path("${spoke.getAttribute('d')}")`;
      pulse.setAttribute('cx', 0); pulse.setAttribute('cy', 0);
      anim = pulse.animate(
        [{ offsetDistance: '100%', opacity: 0 }, { opacity: 1, offset: .2 }, { opacity: 1, offset: .8 }, { offsetDistance: '0%', opacity: 0 }],
        { duration: 1400, iterations: 3, easing: 'ease-in-out' }
      );
    }
  }
  if (svg) {
    document.querySelectorAll('.ew-list li').forEach((li) => {
      li.addEventListener('pointerenter', () => light(li.dataset.hub));
    });
    document.querySelector('.ew-list').addEventListener('pointerleave', () => light(null));
    light('windows', true);
  }
})();

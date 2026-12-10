// Quantos website: small interactions. Everything works without this file; it only adds life.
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

})();

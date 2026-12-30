import { api } from './api.js';
import { html, mount, page, run, onSubmit, openDialog, closeDialog, toast, options, money, date, dateTime, schedule,
  SPORTS, LEVELS, AGES, CARDS, STATUSES, DAYS } from './ui.js';

const TABS = { statistics: 'Статистика', bookings: 'Бронювання', clients: 'Клієнти', centers: 'Центри', halls: 'Зали',
  trainers: 'Тренери', sections: 'Секції', promotions: 'Акції', settings: 'Налаштування' };

const byId = (items, name = 'name') => Object.fromEntries(items.map(i => [i.id, i[name]]));

// Опис полів і колонок кожної сутності. Форми та таблиці будуються з нього автоматично.
const entities = {
  centers: {
    columns: [['Назва', c => c.name], ['Адреса', c => c.address], ['Години роботи', c => `${c.openHour}:00–${c.closeHour}:00`]],
    fields: async () => [['name', 'Назва'], ['address', 'Адреса'], ['openHour', 'Відкриття, година', 'number'], ['closeHour', 'Закриття, година', 'number']]
  },
  halls: {
    columns: [['Назва', h => h.name], ['Центр', h => h.centerName], ['Вид спорту', h => SPORTS[h.sport]], ['Місткість', h => h.capacity],
      ['Ціна за годину', h => money(h.pricePerHour)]],
    fields: async () => [['name', 'Назва'], ['centerId', 'Центр', byId(await api.get('centers'))], ['sport', 'Вид спорту', SPORTS],
      ['capacity', 'Місткість', 'number'], ['pricePerHour', 'Ціна за годину, грн', 'number'], ['description', 'Опис', 'textarea']]
  },
  trainers: {
    columns: [["Ім'я", t => t.fullName], ['Вид спорту', t => SPORTS[t.sport]], ['Досвід, років', t => t.experienceYears]],
    fields: async () => [['fullName', "Ім'я та прізвище"], ['sport', 'Вид спорту', SPORTS], ['experienceYears', 'Досвід, років', 'number'],
      ['bio', 'Про тренера', 'textarea']]
  },
  sections: {
    columns: [['Назва', s => s.name], ['Зал', s => `${s.hallName}, ${s.centerName}`], ['Тренер', s => s.trainerName],
      ['Розклад', s => schedule(s.slots)], ['Ціна', s => money(s.price)]],
    fields: async () => {
      const [halls, trainers] = await Promise.all([api.get('halls'), api.get('trainers')]);
      return [['name', 'Назва'], ['hallId', 'Зал', byId(halls)], ['trainerId', 'Тренер', byId(trainers, 'fullName')],
        ['level', 'Рівень', LEVELS], ['age', 'Вік', AGES], ['capacity', 'Кількість місць', 'number'], ['price', 'Ціна заняття, грн', 'number'],
        ['slots', 'Розклад', 'slots'], ['description', 'Опис', 'textarea']];
    }
  },
  promotions: {
    list: () => api.get('promotions', { onlyActive: 'false' }),
    columns: [['Назва', p => p.title], ['Знижка', p => `${p.discountPercent}%`], ['Вид спорту', p => p.sport ? SPORTS[p.sport] : 'Усі'],
      ['Діє', p => `${date(p.validFrom)}–${date(p.validTo)}`]],
    fields: async () => [['title', 'Назва'], ['discountPercent', 'Знижка, %', 'number'], ['sport', 'Вид спорту', { '': 'Усі', ...SPORTS }],
      ['validFrom', 'Початок', 'date'], ['validTo', 'Завершення', 'date'], ['description', 'Опис', 'textarea']]
  }
};

function field([name, label, type = 'text'], item) {
  const value = item?.[name] ?? '';
  if (type === 'textarea') return html`<label class="wide">${label}<textarea name="${name}" rows="3">${value}</textarea></label>`;
  if (type === 'slots') return html`<div class="wide"><p class="small muted">${label}: дні тижня та година початку (заняття триває 1 годину)</p>
    <div class="row">${Object.entries(DAYS).map(([day, short]) => {
      const slot = item?.slots.find(s => s.day === day);
      return html`<label>${short}<input type="number" min="0" max="23" style="width:68px" data-day="${day}"
        data-duration="${slot?.durationHours ?? 1}" value="${slot?.startHour ?? ''}"></label>`;
    })}</div></div>`;
  if (typeof type === 'object') return html`<label>${label}<select name="${name}">${options(type, value)}</select></label>`;
  return html`<label>${label}<input name="${name}" type="${type}" value="${type === 'date' ? String(value).slice(0, 10) : value}"
    ${type === 'number' ? 'min=0' : ''} required></label>`;
}

async function editEntity(key, item, refresh) {
  const fields = await entities[key].fields();
  const dialog = openDialog(item ? 'Редагування' : 'Новий запис', html`<form class="form two">${fields.map(f => field(f, item))}
    <div class="wide"><button type="submit">Зберегти</button></div></form>`);
  onSubmit(dialog.querySelector('form'), async (data, form) => {
    for (const [name, , type] of fields) {
      if (type === 'number' || name.endsWith('Id')) data[name] = Number(data[name]);
      if (type === 'slots') data.slots = [...form.querySelectorAll('[data-day]')].filter(e => e.value !== '').map(e =>
        ({ day: e.dataset.day, startHour: Number(e.value), durationHours: Number(e.dataset.duration) }));
    }
    if (data.sport === '') data.sport = null;
    await (item ? api.put(`${key}/${item.id}`, data) : api.post(key, data));
    closeDialog();
    toast('Збережено.');
    await refresh();
  });
}

async function entityView(key, root, refresh) {
  const { columns, list } = entities[key];
  const items = await (list?.() ?? api.get(key));
  mount(root, html`<div style="margin-bottom:14px"><button data-add>Додати</button></div>
    <div class="table-wrap"><table><thead><tr>${columns.map(c => html`<th>${c[0]}</th>`)}<th></th></tr></thead>
    <tbody>${items.map(i => html`<tr>${columns.map(c => html`<td>${c[1](i)}</td>`)}<td><div class="row">
      <button class="plain" data-edit="${i.id}">Змінити</button><button class="danger" data-delete="${i.id}">Видалити</button></div></td></tr>`)}
    </tbody></table></div>`);
  root.querySelector('[data-add]').onclick = () => run(() => editEntity(key, null, refresh));
  root.querySelectorAll('[data-edit]').forEach(b =>
    b.onclick = () => run(() => editEntity(key, items.find(i => i.id == b.dataset.edit), refresh)));
  root.querySelectorAll('[data-delete]').forEach(b => b.onclick = () => confirm('Видалити запис?') && run(async () => {
    await api.delete(`${key}/${b.dataset.delete}`);
    toast('Видалено.');
    await refresh();
  }, b));
}

const bars = (items, names) => {
  const max = Math.max(1, ...items.map(i => i.value));
  return items.length ? items.map(i => html`<div class="bar"><span>${names[i.name]}</span>
    <i style="width:${i.value / max * 100}%"></i><b>${i.value}</b></div>`) : 'Даних ще немає.';
};

const views = {
  async statistics(root) {
    const s = await api.get('admin/statistics');
    mount(root, html`<div class="stats">
      <div class="panel"><span class="muted">Клієнтів</span><strong>${s.clients}</strong></div>
      <div class="panel"><span class="muted">Майбутніх бронювань</span><strong>${s.activeBookings}</strong></div>
      <div class="panel"><span class="muted">Дохід від бронювань</span><strong>${money(s.bookingRevenue)}</strong></div>
      <div class="panel"><span class="muted">Дохід від абонементів</span><strong>${money(s.subscriptionRevenue)}</strong></div></div>
      <h2>Бронювання за видами спорту</h2><div class="panel">${bars(s.bookingsBySport, SPORTS)}</div>
      <h2>Клієнти за картками</h2><div class="panel">${bars(s.clientsByCard, CARDS)}</div>`);
  },
  async bookings(root, refresh) {
    const items = await api.get('admin/bookings');
    mount(root, html`<div class="table-wrap"><table><thead><tr><th>№</th><th>Клієнт</th><th>Послуга</th><th>Дата й час</th><th>Вартість</th><th>Стан</th><th></th></tr></thead>
      <tbody>${items.map(b => html`<tr><td>${b.id}</td><td>${b.clientName}</td><td>${b.title}</td><td>${dateTime(b.start)}</td><td>${money(b.totalPrice)}</td>
        <td><span class="status ${b.status}">${STATUSES[b.status]}</span></td>
        <td>${['Pending', 'Confirmed'].includes(b.status) && html`<button class="danger" data-cancel="${b.id}">Скасувати</button>`}</td></tr>`)}</tbody></table></div>`);
    root.querySelectorAll('[data-cancel]').forEach(b => b.onclick = () => confirm('Скасувати бронювання клієнта?') && run(async () => {
      await api.post(`admin/bookings/${b.dataset.cancel}/cancellation`);
      await refresh();
    }, b));
  },
  async clients(root) {
    const clients = await api.get('admin/clients');
    mount(root, html`<div class="table-wrap"><table><thead><tr><th>Клієнт</th><th>Пошта</th><th>Телефон</th><th>Бали</th><th>Картка</th></tr></thead>
      <tbody>${clients.map(c => html`<tr><td>${c.fullName}</td><td>${c.email}</td><td>${c.phone}</td><td>${c.bonusPoints}</td>
        <td><select data-client="${c.id}" aria-label="Картка клієнта">${options(CARDS, c.card)}</select></td></tr>`)}</tbody></table></div>`);
    root.querySelectorAll('[data-client]').forEach(s => s.onchange = () => run(async () => {
      await api.put(`admin/clients/${s.dataset.client}/card`, { card: s.value });
      toast('Картку змінено.');
    }));
  },
  async settings(root) {
    const settings = await api.get('admin/settings');
    const labels = { standardBonusPercent: 'Бонуси за стандартною карткою, %', premiumBonusPercent: 'Бонуси за преміум-карткою, %',
      premiumDiscountPercent: 'Знижка преміум-картки, %', corporateDiscountPercent: 'Знижка корпоративної картки, %',
      maxPointsPercent: 'Максимальна оплата балами, %', premiumCardPrice: 'Ціна преміум-картки, грн',
      reminderHours: 'Нагадувати за, годин', paymentTimeoutMinutes: 'Час на оплату, хвилин' };
    mount(root, html`<form class="form two panel">${Object.entries(labels).map(([key, label]) => field([key, label, 'number'], settings))}
      <div class="wide"><button type="submit">Зберегти</button></div></form>`);
    onSubmit(root.querySelector('form'), async data => {
      await api.put('admin/settings', Object.fromEntries(Object.entries(data).map(([k, v]) => [k, Number(v)])));
      toast('Налаштування збережено.');
    });
  }
};

export async function adminPage(tab) {
  const current = TABS[tab] ? tab : 'statistics';
  mount(page, html`<h1>Адміністрування</h1><div class="tabs">${Object.entries(TABS).map(([key, name]) =>
    html`<a href="#/admin/${key}" class="${key === current ? 'active' : ''}">${name}</a>`)}</div><div id="tab"></div>`);
  const root = page.querySelector('#tab');
  const refresh = () => views[current] ? views[current](root, refresh) : entityView(current, root, refresh);
  await refresh();
}

import { api } from './api.js';
import { html, mount, page, run, onSubmit, toast, money, date, dateTime, SPORTS, CARDS, STATUSES } from './ui.js';
import { openPayment } from './booking.js';
import { sectionCard, promotionCard, bindSections } from './catalog.js';

const TABS = { profile: 'Профіль', bookings: 'Мої бронювання', subscriptions: 'Абонементи', offers: 'Пропозиції', notifications: 'Сповіщення' };

const bookingRow = b => html`<tr>
  <td><b>${b.title}</b><br><span class="small muted">${b.centerName}</span></td>
  <td>${dateTime(b.start)}</td>
  <td>${money(b.totalPrice)}<br><span class="small muted">${b.priceDetails}</span></td>
  <td>${b.status === 'Cancelled' ? '–' : b.pointsEarned}</td>
  <td><span class="status ${b.status}">${STATUSES[b.status]}</span></td>
  <td><div class="row">${b.status === 'Pending' && html`<button data-pay="${b.id}">Оплатити</button>`}
    ${['Pending', 'Confirmed'].includes(b.status) && new Date(b.start) > new Date()
      && html`<button class="danger" data-cancel="${b.id}">Скасувати</button>`}</div></td></tr>`;

const views = {
  async profile(root, user, refresh) {
    mount(root, html`<div class="profile"><div class="form" style="align-content:start">
        ${user.photoUrl ? html`<img class="photo" src="${user.photoUrl}" alt="Фото профілю">`
          : html`<div class="photo" aria-hidden="true">${user.fullName[0]}</div>`}
        <label>Фото (JPG або PNG, до 2 МБ)<input type="file" accept="image/jpeg,image/png"></label></div>
      <div><form class="form two panel">
        <label>Ім'я та прізвище<input name="fullName" value="${user.fullName}" required minlength="3"></label>
        <label>Телефон<input name="phone" type="tel" value="${user.phone}"></label>
        <label class="wide">Електронна пошта<input value="${user.email}" disabled></label>
        <div class="wide"><p class="small muted">Улюблені види спорту</p><div class="row">${Object.entries(SPORTS).map(([key, name]) =>
          html`<label class="check"><input type="checkbox" data-sport="${key}" ${user.preferences.includes(key) ? 'checked' : ''}>${name}</label>`)}</div></div>
        <div><button type="submit">Зберегти</button></div></form>
        ${user.role === 'Client' && html`<h2>Картка клієнта</h2><div class="panel row" style="justify-content:space-between">
          <div><b>${CARDS[user.card]}</b><p class="muted">Бонусних балів: ${user.bonusPoints}</p></div>
          ${user.card === 'Standard' && html`<div class="row"><span class="small muted">Безкоштовні заняття в басейні, знижка й більше балів</span>
            <button class="plain" data-premium>Придбати преміум</button></div>`}</div>`}</div></div>`);
    onSubmit(root.querySelector('form'), async data => {
      const preferences = [...root.querySelectorAll('[data-sport]:checked')].map(e => e.dataset.sport);
      await api.put('profile', { fullName: data.fullName, phone: data.phone || null, preferences });
      toast('Профіль збережено.');
      await refresh();
    });
    root.querySelector('[type=file]').onchange = event => run(async () => {
      const form = new FormData();
      form.append('file', event.target.files[0]);
      await api.post('profile/photo', form);
      await refresh();
    });
    const premium = root.querySelector('[data-premium]');
    if (premium) premium.onclick = () => confirm('Придбати преміум-картку? Оплата тестова.') && run(async () => {
      await api.post('profile/premium-card');
      toast('Преміум-картку активовано.');
      await refresh();
    }, premium);
  },

  async bookings(root, user, refresh) {
    const bookings = await api.get('bookings');
    mount(root, bookings.length ? html`<div class="table-wrap"><table><thead><tr><th>Послуга</th><th>Дата й час</th><th>Вартість</th>
      <th>Бали</th><th>Стан</th><th></th></tr></thead><tbody>${bookings.map(bookingRow)}</tbody></table></div>`
      : html`<p>Бронювань ще немає. <a href="#/">Оберіть секцію</a> або <a href="#/halls">зал</a>.</p>`);
    root.querySelectorAll('[data-pay]').forEach(b =>
      b.onclick = () => openPayment(bookings.find(x => x.id == b.dataset.pay), refresh));
    root.querySelectorAll('[data-cancel]').forEach(b => b.onclick = () => confirm('Скасувати бронювання?') && run(async () => {
      await api.post(`bookings/${b.dataset.cancel}/cancellation`);
      toast('Бронювання скасовано.');
      await refresh();
    }, b));
  },

  async subscriptions(root, user, refresh) {
    const [mine, plans] = await Promise.all([api.get('subscriptions'), api.get('subscriptions/plans')]);
    mount(root, html`${mine.length > 0 && html`<h2 style="margin-top:0">Мої абонементи</h2><div class="table-wrap"><table>
        <thead><tr><th>Тип</th><th>Діє до</th><th>Залишилося занять</th><th>Стан</th></tr></thead>
        <tbody>${mine.map(s => html`<tr><td>${s.name}</td><td>${date(s.validTo)}</td><td>${s.visitsLeft ?? 'Без обмежень'}</td>
          <td>${s.isActive ? 'Активний' : 'Неактивний'}</td></tr>`)}</tbody></table></div>`}
      <h2>Придбати абонемент</h2><div class="grid">${plans.map(p => html`<article class="card"><h3>${p.name}</h3><p>${p.description}</p>
        <footer><span class="price">${money(p.price)}</span><button data-plan="${p.type}">Придбати</button></footer></article>`)}</div>`);
    root.querySelectorAll('[data-plan]').forEach(b => b.onclick = () => confirm('Придбати абонемент? Оплата тестова.') && run(async () => {
      await api.post('subscriptions', { type: b.dataset.plan });
      toast('Абонемент придбано.');
      await refresh();
    }, b));
  },

  async offers(root) {
    const offers = await api.get('profile/offers');
    mount(root, html`<p class="muted">Добираємо за улюбленими видами спорту з вашого профілю.</p>
      <h2>Акції для вас</h2>${offers.promotions.length ? html`<div class="grid">${offers.promotions.map(promotionCard)}</div>` : 'Зараз акцій немає.'}
      <h2>Секції для вас</h2>${offers.sections.length ? html`<div class="grid">${offers.sections.map(sectionCard)}</div>`
        : html`Вкажіть улюблені види спорту в <a href="#/cabinet/profile">профілі</a>.`}`);
    bindSections(root, offers.sections);
  },

  async notifications(root, user, refresh) {
    const items = await api.get('notifications');
    mount(root, items.length ? html`<div class="form"><div><button class="plain" data-read>Позначити всі прочитаними</button></div>
      ${items.map(n => html`<article class="card note ${n.isRead ? '' : 'unread'}"><h3>${n.title}</h3><p>${n.body}</p>
        <p class="small muted">${dateTime(n.createdAt)}</p></article>`)}</div>` : html`<p>Сповіщень ще немає.</p>`);
    const read = root.querySelector('[data-read]');
    if (read) read.onclick = () => run(async () => { await api.put('notifications/read'); await refresh(); }, read);
  }
};

export async function cabinetPage(tab, user, refresh) {
  const current = views[tab] ? tab : 'profile';
  mount(page, html`<h1>Особистий кабінет</h1><div class="tabs">${Object.entries(TABS).map(([key, name]) =>
    html`<a href="#/cabinet/${key}" class="${key === current ? 'active' : ''}">${name}</a>`)}</div><div id="tab"></div>`);
  await views[current](page.querySelector('#tab'), user, refresh);
}

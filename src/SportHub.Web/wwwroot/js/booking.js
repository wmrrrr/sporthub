import { api } from './api.js';
import { html, mount, openDialog, closeDialog, toast, run, money, dateTime, isoDate } from './ui.js';

const EXTRAS = { Equipment: 'Оренда інвентарю, 100 грн', Towel: 'Рушник, 40 грн', PersonalTrainer: 'Персональний тренер, 300 грн' };

// Вікно бронювання. target – зал або секція з каталогу.
export function openBooking(target, isSection) {
  const today = isoDate(new Date());
  const dialog = openDialog(target.name, html`
    <div class="form">
      ${!isSection && html`<div class="row">
        <label>Дата<input type="date" name="date" value="${today}" min="${today}"></label>
        <label>Тривалість<select name="hours"><option value="1">1 година</option><option value="2">2 години</option>
          <option value="3">3 години</option><option value="4">4 години</option></select></label></div>`}
      <div><p class="small muted">${isSection ? 'Оберіть заняття' : 'Оберіть час початку'}</p>
        <div class="slots ${isSection && 'wide'}"></div></div>
      <div>${Object.entries(EXTRAS).map(([key, name]) =>
        html`<label class="check"><input type="checkbox" data-extra="${key}">${name}</label>`)}</div>
      <div>${isSection && html`<label class="check"><input type="checkbox" name="subscription">Використати абонемент</label>`}
        <label class="check"><input type="checkbox" name="points">Оплатити частину бонусними балами</label></div>
      <div class="quote"><p class="muted">Оберіть час, щоб побачити вартість.</p></div>
      <button data-book disabled>Забронювати</button>
    </div>`);
  const $ = selector => dialog.querySelector(selector);
  let start = null;

  const input = () => ({
    [isSection ? 'sectionId' : 'hallId']: target.id,
    start,
    hours: Number($('[name=hours]')?.value ?? 1),
    extras: [...dialog.querySelectorAll('[data-extra]:checked')].map(e => e.dataset.extra).join(', ') || 'None',
    useSubscription: $('[name=subscription]')?.checked ?? false,
    usePoints: $('[name=points]').checked
  });

  async function loadSlots() {
    start = null;
    const slots = isSection
      ? (await api.get(`sections/${target.id}/sessions`)).map(s =>
          ({ start: s.start, free: s.freePlaces > 0, text: `${dateTime(s.start)}, місць: ${s.freePlaces}` }))
      : (await api.get(`halls/${target.id}/hours`, { date: $('[name=date]').value })).map(h =>
          ({ start: `${$('[name=date]').value}T${String(h.hour).padStart(2, '0')}:00:00`, free: h.isFree, text: `${h.hour}:00` }));
    mount($('.slots'), slots.length
      ? slots.map(s => html`<button data-start="${s.start}" ${s.free ? '' : 'disabled'}>${s.text}</button>`)
      : html`<p class="muted">Найближчими днями занять немає.</p>`);
    dialog.querySelectorAll('[data-start]').forEach(button => button.onclick = () => {
      dialog.querySelector('.slots .selected')?.classList.remove('selected');
      button.classList.add('selected');
      start = button.dataset.start;
      updateQuote();
    });
    updateQuote();
  }

  async function updateQuote() {
    $('[data-book]').disabled = true;
    if (!start) return mount($('.quote'), html`<p class="muted">Оберіть час, щоб побачити вартість.</p>`);
    try {
      const quote = await api.post('bookings/quote', input());
      mount($('.quote'), html`${quote.lines.map(l => html`<div><span>${l.name}</span><span>${money(l.amount)}</span></div>`)}
        <div class="total"><span>До сплати</span><span>${money(quote.total)}</span></div>`);
      $('[data-book]').disabled = false;
    } catch (error) {
      if (error.status === 401) { closeDialog(); location.hash = '#/login'; toast(error.message, true); return; }
      mount($('.quote'), html`<p>${error.message}</p>`);
    }
  }

  dialog.querySelectorAll('input[type=checkbox]').forEach(e => e.onchange = updateQuote);
  if (!isSection) {
    $('[name=date]').onchange = () => run(loadSlots);
    $('[name=hours]').onchange = updateQuote;
  }
  $('[data-book]').onclick = event =>
    run(async () => openPayment(await api.post('bookings', input())), event.target);
  run(loadSlots);
}

// Підтвердження замовлення та тестова оплата. Дані картки не запитуються.
export function openPayment(booking, onPaid = () => { location.hash = '#/cabinet/bookings'; }) {
  const dialog = openDialog('Підтвердження замовлення', html`
    <div class="form"><p><b>${booking.title}</b><br>${booking.centerName}, ${booking.hallName}<br>${dateTime(booking.start)}</p>
      <div class="quote"><div class="total" style="border:0;margin:0;padding:0"><span>До сплати</span><span>${money(booking.totalPrice)}</span></div></div>
      <p class="small muted">Оплата тестова: гроші не списуються. Неоплачене бронювання скасовується автоматично.</p>
      <div class="row"><button data-pay>${booking.totalPrice > 0 ? 'Оплатити' : 'Підтвердити'}</button>
        <button class="plain" data-later>Оплатити пізніше</button></div></div>`);
  dialog.querySelector('[data-pay]').onclick = event => run(async () => {
    const paid = await api.post(`bookings/${booking.id}/payment`);
    closeDialog();
    toast(`Бронювання підтверджено. Нараховано балів: ${paid.pointsEarned}.`);
    onPaid();
  }, event.target);
  dialog.querySelector('[data-later]').onclick = () => { closeDialog(); onPaid(); };
}

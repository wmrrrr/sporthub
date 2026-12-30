import { api } from './api.js';
import { html, mount, page, options, sportLabel, money, date, schedule, SPORTS, LEVELS, AGES } from './ui.js';
import { openBooking } from './booking.js';

const { Any: anyLevel, ...levelFilter } = LEVELS;
const { Any: anyAge, ...ageFilter } = AGES;

export const sectionCard = s => html`<article class="card">
  ${sportLabel(s.sport)}<h3>${s.name}</h3><p>${s.description}</p>
  <div><span class="tag">${LEVELS[s.level]}</span><span class="tag">${AGES[s.age]}</span><span class="tag">до ${s.capacity} осіб</span></div>
  <p class="small muted">${s.centerName}, ${s.hallName}<br>Тренер: ${s.trainerName}<br>${schedule(s.slots)}</p>
  <footer><span class="price">${money(s.price)} <small>/ заняття</small></span>
    <button data-section="${s.id}">Записатися</button></footer></article>`;

const hallCard = h => html`<article class="card">
  ${sportLabel(h.sport)}<h3>${h.name}</h3><p>${h.description}</p>
  <p class="small muted">${h.centerName}<br>Місткість: ${h.capacity} осіб</p>
  <footer><span class="price">${money(h.pricePerHour)} <small>/ година</small></span>
    <button data-hall="${h.id}">Забронювати</button></footer></article>`;

export const promotionCard = p => html`<article class="card">
  <span class="price">−${p.discountPercent}%</span><h3>${p.title}</h3><p>${p.description}</p>
  <p class="small muted">${p.sport ? SPORTS[p.sport] : 'Усі види спорту'}, до ${date(p.validTo)}</p></article>`;

export function bindSections(root, sections) {
  root.querySelectorAll('[data-section]').forEach(b =>
    b.onclick = () => openBooking(sections.find(s => s.id == b.dataset.section), true));
}

export async function sectionsPage() {
  mount(page, html`<h1>Спортивні секції</h1><p class="muted">Групові заняття з тренером у центрах SportHub.</p>
    <form class="filters">
      <label>Вид спорту<select name="sport">${options(SPORTS, '', 'Усі')}</select></label>
      <label>Рівень підготовки<select name="level">${options(levelFilter, '', 'Усі')}</select></label>
      <label>Вікова категорія<select name="age">${options(ageFilter, '', 'Усі')}</select></label></form>
    <div class="grid" id="list"></div>
    <section id="promotions"></section>`);
  const form = page.querySelector('form');
  const list = page.querySelector('#list');
  const load = async () => {
    const sections = await api.get('sections', Object.fromEntries(new FormData(form)));
    mount(list, sections.length ? sections.map(sectionCard) : html`<p>За цими фільтрами секцій немає. Змініть умови пошуку.</p>`);
    bindSections(list, sections);
  };
  form.onchange = load;
  await load();
  const promotions = await api.get('promotions');
  if (promotions.length) mount(page.querySelector('#promotions'),
    html`<h2>Чинні акції</h2><div class="grid">${promotions.map(promotionCard)}</div>`);
}

export async function hallsPage() {
  const centers = await api.get('centers');
  mount(page, html`<h1>Оренда залів</h1><p class="muted">Зал бронюється цілком, від 1 до 4 годин.</p>
    <form class="filters">
      <label>Вид спорту<select name="sport">${options(SPORTS, '', 'Усі')}</select></label>
      <label>Центр<select name="centerId">${options(Object.fromEntries(centers.map(c => [c.id, c.name])), '', 'Усі')}</select></label></form>
    <div class="grid" id="list"></div>`);
  const form = page.querySelector('form');
  const list = page.querySelector('#list');
  const load = async () => {
    const halls = await api.get('halls', Object.fromEntries(new FormData(form)));
    mount(list, halls.length ? halls.map(hallCard) : html`<p>За цими фільтрами залів немає. Змініть умови пошуку.</p>`);
    list.querySelectorAll('[data-hall]').forEach(b =>
      b.onclick = () => openBooking(halls.find(h => h.id == b.dataset.hall), false));
  };
  form.onchange = load;
  await load();
}

export async function trainersPage() {
  const trainers = await api.get('trainers');
  mount(page, html`<h1>Тренери</h1><div class="grid" style="margin-top:20px">${trainers.map(t => html`<article class="card">
    ${sportLabel(t.sport)}<h3>${t.fullName}</h3><p>${t.bio}</p><p class="small muted">Досвід, років: ${t.experienceYears}</p></article>`)}</div>`);
}

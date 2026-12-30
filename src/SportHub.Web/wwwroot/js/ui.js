// Спільні допоміжні функції інтерфейсу.
export const SPORTS = { Football: 'Футбол', Yoga: 'Йога', Fitness: 'Фітнес', Swimming: 'Плавання', Basketball: 'Баскетбол', Tennis: 'Теніс' };
export const LEVELS = { Any: 'Будь-який рівень', Beginner: 'Початковий', Intermediate: 'Середній', Advanced: 'Високий' };
export const AGES = { Any: 'Для всіх', Kids: 'Діти', Teens: 'Підлітки', Adults: 'Дорослі' };
export const CARDS = { Standard: 'Стандартна', Premium: 'Преміум', Corporate: 'Корпоративна' };
export const STATUSES = { Pending: 'Очікує оплати', Confirmed: 'Підтверджено', Completed: 'Завершено', Cancelled: 'Скасовано' };
export const DAYS = { Monday: 'Пн', Tuesday: 'Вт', Wednesday: 'Ср', Thursday: 'Чт', Friday: 'Пт', Saturday: 'Сб', Sunday: 'Нд' };

const ESCAPES = { '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' };
class Safe { constructor(value) { this.value = value; } }

const render = value =>
  value instanceof Safe ? value.value
    : Array.isArray(value) ? value.map(render).join('')
      : value === null || value === undefined || value === false ? ''
        : String(value).replace(/[&<>"']/g, c => ESCAPES[c]);

// Шаблон, що екранує всі підставлені значення (захист від XSS).
export const html = (strings, ...values) =>
  new Safe(strings.reduce((result, part, i) => result + render(values[i - 1]) + part));

export const page = document.getElementById('page');
const dialog = document.getElementById('dialog');
const toastBox = document.getElementById('toast');

export const mount = (element, content) => { element.innerHTML = render(content); };

export function openDialog(title, content) {
  mount(dialog, html`<div class="dialog-head"><h2 style="margin:0">${title}</h2>
    <button class="plain" data-close aria-label="Закрити">✕</button></div>${content}`);
  dialog.querySelector('[data-close]').onclick = () => dialog.close();
  if (!dialog.open) dialog.showModal();
  return dialog;
}
export const closeDialog = () => dialog.close();

let toastTimer;
export function toast(message, isError = false) {
  toastBox.textContent = message;
  toastBox.className = isError ? 'show error' : 'show';
  clearTimeout(toastTimer);
  toastTimer = setTimeout(() => { toastBox.className = ''; }, 4000);
}

// Виконує дію, блокує кнопку на час запиту й показує помилку.
export async function run(action, button) {
  if (button) button.disabled = true;
  try {
    await action();
  } catch (error) {
    toast(error.message, true);
    if (error.status === 401) { dialog.close(); location.hash = '#/login'; }
  } finally {
    if (button) button.disabled = false;
  }
}

export function onSubmit(form, action) {
  form.onsubmit = event => {
    event.preventDefault();
    run(() => action(Object.fromEntries(new FormData(form)), form), form.querySelector('[type=submit]'));
  };
}

export const options = (map, selected, empty) => html`
  ${empty !== undefined && html`<option value="">${empty}</option>`}
  ${Object.entries(map).map(([key, name]) => key == selected
    ? html`<option value="${key}" selected>${name}</option>` : html`<option value="${key}">${name}</option>`)}`;

export const sportLabel = sport => html`<span class="sport" style="background:var(--${sport})">${SPORTS[sport]}</span>`;
export const money = value => `${Number(value).toLocaleString('uk-UA', { maximumFractionDigits: 2 })} грн`;
export const date = value => new Date(value).toLocaleDateString('uk-UA');
export const dateTime = value => new Date(value).toLocaleString('uk-UA', { dateStyle: 'short', timeStyle: 'short' });
export const isoDate = value => `${value.getFullYear()}-${String(value.getMonth() + 1).padStart(2, '0')}-${String(value.getDate()).padStart(2, '0')}`;
export const schedule = slots => slots.map(s => `${DAYS[s.day]} ${s.startHour}:00`).join(', ');

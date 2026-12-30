import { api } from './api.js';
import { html, mount, page, run, onSubmit, toast } from './ui.js';
import { sectionsPage, hallsPage, trainersPage } from './catalog.js';
import { cabinetPage } from './cabinet.js';
import { adminPage } from './admin.js';

let user = null;

async function loadUser() {
  try { user = await api.get('auth/me'); } catch { user = null; }
}

async function renderNav(route) {
  const unread = user ? (await api.get('notifications')).filter(n => !n.isRead).length : 0;
  const link = (path, name, extra) => html`<a href="#/${path}" class="${route === path.split('/')[0] ? 'active' : ''}">${name}${extra}</a>`;
  mount(document.getElementById('nav'), html`${link('', 'Секції')}${link('halls', 'Зали')}${link('trainers', 'Тренери')}<span class="spacer"></span>
    ${user?.role === 'Admin' && link('admin', 'Адміністрування')}
    ${user ? html`${link('cabinet', 'Кабінет', unread > 0 && html`<span class="badge">${unread}</span>`)}<button class="plain" id="logout">Вийти</button>`
      : link('login', 'Увійти')}`);
  const logout = document.getElementById('logout');
  if (logout) logout.onclick = () => run(async () => {
    await api.post('auth/logout');
    user = null;
    location.hash === '#/' ? navigate() : location.hash = '#/';
  });
}

function loginPage(mode) {
  const isRegister = mode === 'register';
  mount(page, html`<div class="panel narrow"><h1>${isRegister ? 'Реєстрація' : 'Вхід'}</h1>
    <form class="form" style="margin:18px 0">
      ${isRegister && html`<label>Ім'я та прізвище<input name="fullName" required minlength="3" autocomplete="name"></label>
        <label>Телефон<input name="phone" type="tel" autocomplete="tel"></label>`}
      <label>Електронна пошта<input name="email" type="email" required autocomplete="email"></label>
      <label>Пароль${isRegister && ' (від 8 символів)'}<input name="password" type="password" required ${isRegister ? 'minlength=8' : ''}
        autocomplete="${isRegister ? 'new-password' : 'current-password'}"></label>
      <button type="submit">${isRegister ? 'Зареєструватися' : 'Увійти'}</button></form>
    <p>${isRegister ? html`Вже маєте акаунт? <a href="#/login">Увійти</a>` : html`Ще не з нами? <a href="#/login/register">Зареєструватися</a>`}</p></div>`);
  onSubmit(page.querySelector('form'), async data => {
    if (isRegister) data.phone ||= null;
    user = await api.post(isRegister ? 'auth/register' : 'auth/login', data);
    location.hash = user.role === 'Admin' ? '#/admin' : '#/';
  });
}

async function navigate() {
  const [route = '', tab] = location.hash.slice(2).split('/');
  await run(async () => {
    if (['cabinet', 'admin'].includes(route)) await loadUser();
    await renderNav(route);
    if (['cabinet', 'admin'].includes(route) && !user) return void (location.hash = '#/login');
    if (route === 'admin' && user.role !== 'Admin') return void toast('Недостатньо прав.', true);
    switch (route) {
      case 'halls': return hallsPage();
      case 'trainers': return trainersPage();
      case 'login': return loginPage(tab);
      case 'cabinet': return cabinetPage(tab, user, navigate);
      case 'admin': return adminPage(tab);
      default: return sectionsPage();
    }
  });
}

addEventListener('hashchange', navigate);
await loadUser();
await navigate();

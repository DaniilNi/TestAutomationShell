import { test, expect } from '@playwright/test';

import { TARGET_URL }
from '../utils/env';

test('Protected routes', async ({ page }) => {

  const protectedRoutes = [
    '/admin',
    '/dashboard',
    '/profile',
    '/settings'
  ]; // Адреса доступные только авторизорованным

  for (const route of protectedRoutes) { // 

    const url =
      new URL(route, TARGET_URL)
        .toString(); // Собирание ссылки из ограниченного адреса и исходного url

    const response = await page.goto(url); // Попытка перейти по собранному адресу

    await page.waitForTimeout(2000); // Ожидание ответа

    const currentUrl = page.url(); // Получение текущего url
    const status = response?.status() || 200; // Получение статуса

    console.log(
      `${route} -> ${currentUrl} (Status: ${status})`
    ); // Сообщение о статусе

    const redirected =
      status >= 400 || // Статус выше 400(ошибка)
      currentUrl.includes('login') || // Текущий адрес - страница регистрации
      currentUrl.includes('auth') || // Текущий адрес - страница аутентификации
      currentUrl === TARGET_URL || // Текущий адрес - исходный
      currentUrl === `${TARGET_URL}/` || // Текущий адрес - исходный
      await page.locator('#login-button').isVisible() || // Кнопка регистрации видна
      (await page.locator('body').innerText()).trim() === ''; // Или на странице нет текста

    expect(redirected)
      .toBeTruthy(); // Проверка на наличие одного из факторов провала
  }
});

import { test, expect } from '@playwright/test';

import { TARGET_URL }
from '../utils/env';

test('Registration form', async ({ page }) => {

  await page.goto(TARGET_URL); // Ожидание загрузки страницы

  const registerLink = page.locator(`
    a:has-text("Register"),
    a:has-text("Sign up"),
    a:has-text("Регистрация")
  `).first(); // Получение ссылок на страницу регистрации(берётся только первая)

  if (await registerLink.count() === 0) { // Если ссылок не найдено

    console.log(
      'Registration page not found'
    ); // Сообщить в терминал

    return;
  } // Проверка наличия ссылок

  await registerLink.click(); // Переход по ссылке

  await page.waitForLoadState(
    'networkidle'
  ); // Ожидание прогрузки

  const inputs =
    page.locator('input'); // Получение полей ввода

  const count =
    await inputs.count(); // Счётчик полей ввода

  expect(count)
    .toBeGreaterThan(0); // Проверка наличия полей ввода

  console.log(
    'Registration form exists'
  ); // "Форма регистрации существует"
});

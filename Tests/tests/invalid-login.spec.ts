import { test, expect } from '@playwright/test';

import { TARGET_URL }
from '../utils/env';

import { findLoginFields }
from '../utils/auth-helpers';

test('Invalid login', async ({ page }) => {

  await page.goto(TARGET_URL); // Ожидание загрузки страницы

  const {
    username,
    password,
    submit
  } = await findLoginFields(page); // Все поля с вводом имени и пароля, а также кнопкой отправки

  await username.fill('wronguser'); // Ввод неверного логина

  await password.fill('wrongpassword'); // Ввод неверного пароля

  await submit.click(); // Нажать кнопку "submit"

  await page.waitForTimeout(2000); // Ожидание прогрузки

  const bodyText =
    await page.locator('body').innerText(); // Весь видимый текст body страницы

  expect(
    bodyText.toLowerCase() // Перевод текста body в прописной
  ).toMatch(
    /error|invalid|incorrect|failed/ // Обнаружение текстов ошибок в тексте
  ); // Поиск сообщений об ошибке на всей странице

  console.log(
    'Invalid login validation passed'
  ); // "Защита от неверных данных при регистрации работает!"
});

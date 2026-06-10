import { test, expect } from '@playwright/test';

import { TARGET_URL }
from '../utils/env';

import { findLoginFields }
from '../utils/auth-helpers';

test('Successful login', async ({ page }) => {

  await page.goto(TARGET_URL); // Ожидание загрузки страницы

  const {
    username,
    password,
    submit
  } = await findLoginFields(page); // Получение всех полей ввода логина и пароля, а тажке кнопки подачи

  await username.fill(
    process.env.TEST_USERNAME || 'test'
  ); // Ввод логина переменной окружения, либо тестового логина

  await password.fill(
    process.env.TEST_PASSWORD || 'test'
  ); // Ввод пароля переменной окружения, либо тестового пароля

  await submit.click(); // Нажатие подачи

  await page.waitForLoadState(
    'networkidle'
  ); // Ожидание загрузки

  expect(page.url())
    .not.toContain('login'); // Проверка нахождения на странице регистрации

  console.log('Login successful'); // "Регистрация успешна!"
});

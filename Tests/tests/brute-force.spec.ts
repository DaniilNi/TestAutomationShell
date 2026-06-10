import { test, expect } from '@playwright/test';

import { TARGET_URL }
from '../utils/env';

import { findLoginFields }
from '../utils/auth-helpers';

test('Brute force protection', async ({ page }) => {

  await page.goto(TARGET_URL); // Ожидание загрузки страницы

  for (let i = 0; i < 5; i++) { // Цикл неверной регистрации

    const {
      username,
      password,
      submit
    } = await findLoginFields(page); // Все поля ввода логина и пароля, а также кнопок отправки на странице

    await username.fill('wrong'); // Ввод неверного логина

    await password.fill('wrong'); // Ввод неверного пароля

    await submit.click(); // Нажатие кнопки подтвердить

    await page.waitForTimeout(1000); // Ожидание прогрузки
  }

  const bodyText =
    await page.locator('body')
      .innerText(); // Весь видимый текст в body страницы

  const protectionDetected =
    /blocked|locked|too many/i
      .test(bodyText); // Проверка на сообщения о блокировке после brute-force'а

  console.log(
    `Protection detected:
    ${protectionDetected}`
  ); // Результат проверки

  expect(protectionDetected).toBeTruthy(); // Проверка, что сообщение найдено
});

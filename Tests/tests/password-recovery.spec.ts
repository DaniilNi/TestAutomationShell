import { test, expect } from '@playwright/test';

import { TARGET_URL }
from '../utils/env';

test('Password recovery', async ({ page }) => {

  await page.goto(TARGET_URL); // Ожидание загрузки страницы

  const forgotPassword = page.locator(`
    a:has-text("Forgot"),
    a:has-text("Reset"),
    a:has-text("Забыли")
  `).first(); // Получение ссылок на страницу "восстановление пароля"(Берётся только первая)

  await expect(forgotPassword)
  .toBeVisible(); // Проверка видимости ссылки

  await forgotPassword.click(); // Переход по ссылке

  await page.waitForLoadState(
    'networkidle'
  ); // Ожидание загрузки

  expect(page.url())
    .toMatch(/reset|recover|forgot/i); // Проверка перехода на страницу восстановления пароля через url
  
  const emailField = page.locator(`
    input[type="email"],
    input[name*="email" i],
    input[id*="email" i]
  `).first(); // Поиск поля email(берётся только первое)

  await expect(emailField)
    .toBeVisible(); // Проверка видимости поля

  await emailField.fill(
    'test@example.com'
  ); // Ввод тестового адреса

  const submitButton = page.locator(`
    button[type="submit"],
    button:has-text("Send"),
    button:has-text("Reset"),
    button:has-text("Отправить"),
    button:has-text("Сбросить")
  `).first(); // Поиск кнопки отправки

  await expect(submitButton)
    .toBeVisible(); // Проверка видимости кнопки

  await submitButton.click(); // Нажатие

  await page.waitForTimeout(2000);

  await page.waitForLoadState(
    'networkidle'
  ); // Ожидание прогрузки

  const bodyText =
    await page.locator('body')
      .innerText(); // Просмотр body

  const recoveryAccepted =
    /email sent|check your email|link sent|instructions sent|успешно|отправлено|проверьте почту|письмо отправлено|ссылка отправлена/i
      .test(bodyText); // Поиск сообщений в body

  expect(recoveryAccepted)
    .toBeTruthy(); // Проверка наличия сообщений

  console.log(
    'Password recovery works'
  ); // "Восстановление пароля работает!"
});

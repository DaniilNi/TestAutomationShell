import { test, expect } from '@playwright/test';

import { TARGET_URL }
from '../utils/env';

test('Email confirmation validation', async ({ page }) => {

  await page.goto(TARGET_URL); // Ожидание загрузки страницы

  const emailInputs = page.locator(`
    input[type="email"]
  `); // Все поля ввода электронной почты на странице

  const count =
    await emailInputs.count(); // Счётчик полей эПочты

  for (let i = 0; i < count; i++) { // Цикл обработки полей

    const input =
      emailInputs.nth(i); // получение индекса поля

    await input.fill('invalid-email'); // Ввод неверного формата почты

    const isValid =
      await input.evaluate(el => // Проверка непосредственно в браузере
        (el as HTMLInputElement) // Приведение элемента к типу HTMLInputElement
          .checkValidity() // Проверка ограничений поля
      ); // Проверка ответа на ввод неправильных данных

    expect(isValid)
      .toBeFalsy(); // Введённые данные должны считаться неверными
  }

  console.log(
    'Email validation passed'
  ); // "!"
});

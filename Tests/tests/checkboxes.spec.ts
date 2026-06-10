import { test, expect } from '@playwright/test';
import { TARGET_URL } from '../utils/env';

test('Checkbox functionality', async ({ page }) => {

  await page.goto(TARGET_URL); // Ожидание загрузки страницы

  const checkboxes =
    page.locator('input[type="checkbox"]'); // Все чекбоксы на странице

  const count = await checkboxes.count(); // Счётчик чекбоксов

  console.log(`Checkboxes found: ${count}`); // Количество чекбоксов

  for (let i = 0; i < count; i++) { // Перебор чекбоксов

    const checkbox = checkboxes.nth(i); // Получение индекса чекбокса

    if (!(await checkbox.isVisible())) { // Если чекбокс не видим
      continue; // Перейти к следующему
    } // Проверка видимости чекбокса

    await checkbox.check(); // Пометить чекбокс

    expect(
      await checkbox.isChecked()
    ).toBeTruthy(); // Проверка, что чекбокс помечен

    await checkbox.uncheck(); // Убрать пометку

    expect(
      await checkbox.isChecked()
    ).toBeFalsy(); // Проверка, что чекбокс не помечен

    console.log(`Checkbox ${i} tested`); // "Чекбокс прошёл проверку!"
  }
});

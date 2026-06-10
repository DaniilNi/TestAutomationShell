import { test, expect } from '@playwright/test';
import { TARGET_URL } from '../utils/env';

test('Radio buttons functionality', async ({ page }) => {

  await page.goto(TARGET_URL); // Ожидание загрузки страницы

  const radios =
    page.locator('input[type="radio"]'); // Получение кнопок типа "radio"

  const count = await radios.count(); // Счётчик кнопок

  console.log(`Radio buttons found: ${count}`); // Вывод количества кнопок

  for (let i = 0; i < count; i++) { // Перебор кнопок

    const radio = radios.nth(i); // Получение индекса кнопки

    if (!(await radio.isVisible())) { // Если кнопка не видима
      continue; // Перейти к следующей
    } // Проверка видимости поля

    await radio.check(); // Нажатие

    expect(
      await radio.isChecked()
    ).toBeTruthy(); // Проверка пометки кнопки

    console.log(`Radio ${i} tested`); // "Кнопка проверена!"
  }
});

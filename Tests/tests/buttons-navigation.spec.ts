import { test, expect } from '@playwright/test';
import { TARGET_URL } from '../utils/env';

test('Navigation buttons', async ({ page }) => { 

  await page.goto(TARGET_URL); // Ожидание загрузки страницы

  const buttons = page.locator(`
    button,
    input[type="button"]
  `); // Все кнопки на странице

  const count = await buttons.count(); // Счётчик кнопок

  console.log(`Buttons found: ${count}`); // Вывод количества кнопок

  for (let i = 0; i < count; i++) { // Цикл перебора кнопок

    const button = buttons.nth(i); // Получение индекса кнопки

    if (!(await button.isVisible())) { // Если кнопка не видима
      continue; // Перейти к следующей кнопке
    } // Проверка видимости кнопки

    const oldUrl = page.url(); // Текущий url

    try {

      await button.click({
        timeout: 3000
      }); // Нажатие кнопки и ожидание

      await page.waitForTimeout(1000); // Пауза

      const newUrl = page.url(); // Текущий url после нажатия

      console.log(
        `Button ${i}: ${oldUrl} -> ${newUrl}`
      ); // Вывод URL до и после нажатия

    } catch { // Обработка ошибки

      console.log(
        `Button ${i} not clickable`
      ); // Сообщение о невозможности нажатия
    }

    await page.goto(TARGET_URL); // Возврат на исходную страницу
  }
});

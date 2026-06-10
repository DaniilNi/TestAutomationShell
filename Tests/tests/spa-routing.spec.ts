import { test, expect } from '@playwright/test';
import { TARGET_URL } from '../utils/env';

test('SPA routing', async ({ page }) => {

  await page.goto(TARGET_URL); // Ожидание загрузки страницы

  const links = page.locator('a'); // Получение ссылок "a" на странице

  const count = await links.count(); // Счётчик ссылок

  console.log(`SPA links found: ${count}`); // Вывод количества ссылок

  for (let i = 0; i < count; i++) { // Цикл перебора ссылок

    const link = links.nth(i); // Получение индекса ссылки

    if (!(await link.isVisible())) { // Если ссылка не видима
      continue; // Пропустить
    } // Проверка видимости ссылки

    const oldUrl = page.url(); // Получение текущего url

    try {

      await link.click({
        timeout: 3000
      }); // Переход по ссылки и ожидание

      await page.waitForTimeout(1000); // Пауза для прогрузки страницы

      const newUrl = page.url(); // Получение текущего url после перехода

      if (newUrl !== oldUrl) { // Если url поменялся

        console.log(
          `SPA route changed:
          ${oldUrl} -> ${newUrl}`
          // Вывести сообщение об изменении SPA route
        );
      } // Проверка изменения url

    } catch {

      console.log(
        `SPA route failed`
      ); // Сообщение о провале
    }

    await page.goto(TARGET_URL); // Возвращение на исходную страницу
  }
});

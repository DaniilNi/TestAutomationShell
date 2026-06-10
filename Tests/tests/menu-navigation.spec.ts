import { test, expect } from '@playwright/test';
import { TARGET_URL } from '../utils/env';

test('Menu navigation', async ({ page }) => {

  await page.goto(TARGET_URL); // Ожидание загрузки страницы

  const menuItems = page.locator(`
    nav a,
    header a,
    [role="menuitem"]
  `); // Получение всех элементов меню страницы

  const count = await menuItems.count(); // Счётчик элементов

  console.log(`Menu items found: ${count}`); // Вывод количества элементов

  for (let i = 0; i < count; i++) { // Перебор элементов

    const item = menuItems.nth(i); // Получение индекса элемента

    if (!(await item.isVisible())) { // Если элемент не видим
      continue; // Пропустить
    } // Проверка видимости элемента

    const href =
      await item.getAttribute('href'); // Получение значения атрибута href

    if (!href || href.startsWith('#')) { // Если href нет или он начинается с #
      continue; // Перейти к следующему элементу
    } // Проверка адреса ссылки элемента

    const currentUrl = page.url(); // Получение текущего url

    await item.click(); // Нажатие на элемент

    await page.waitForLoadState('networkidle'); // Ожидание загрузки

    const newUrl = page.url(); // Получение текущего url

    expect(newUrl).not.toBe(currentUrl); // Проверка обновления url

    expect(newUrl).not.toContain('404'); // Проверка существования страницы на новом url

    console.log(`Menu item ${i} passed`); // "Элемент прошёл проверку!"

    await page.goto(TARGET_URL); // Возращение на исходную страницу
  }
});

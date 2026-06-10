import { test, expect } from '@playwright/test';

import { TARGET_URL }
from '../utils/env';

test('Add item to cart', async ({ page }) => {

  await page.goto(TARGET_URL); // Переход на страницу

  const addToCartButton = page.locator(`
    button:has-text("Add"),
    button:has-text("Cart"),
    button:has-text("Купить"),
    button:has-text("В корзину"),
    button:has-text("Добавить")
  `).first(); // Получение кнопок добавления в корзина(берётся только первая)

  await expect(addToCartButton)
    .toBeVisible(); // Проверка видимости

  await addToCartButton.click(); // Нажатие

  const cartLink = page.locator(`
    a:has-text("Cart"),
    a:has-text("Basket"),
    a:has-text("Корзина"),
    button:has-text("Корзина")
  `).first(); // Получение ссылок на корзину(берётся только первая)

  await expect(cartLink)
    .toBeVisible(); // Проверка видимости ссылки

  await cartLink.click(); // Переход по ссылке

  await page.waitForLoadState(
    'networkidle'
  ); // Ожидание загрузки

  const bodyText =
    await page.locator('body')
      .innerText(); // Получение содержимого body

  const itemExists =
    !/empty cart|корзина пуста/i
      .test(bodyText); // Проверка наличия сообщений о пустоте корзины в body

  expect(itemExists)
    .toBeTruthy(); // Проверка, что предмет добавился

  console.log(
    'Add to cart works'
  ); // "Корзина работает!"
});
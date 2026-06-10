import { test, expect } from '@playwright/test';
import { TARGET_URL } from '../utils/env';

test('Dropdown functionality', async ({ page }) => {

  await page.goto(TARGET_URL); // Ожидание загрузки страницы

  const dropdowns = page.locator('select'); // Все элементы с выбором определённых значений(select) на странице

  const count = await dropdowns.count(); // Счётчик элементов

  console.log(`Dropdowns found: ${count}`); // Вывод количества элементов

  for (let i = 0; i < count; i++) { // Цикл обработки элементов

    const dropdown = dropdowns.nth(i); // Получение индекса элемента

    if (!(await dropdown.isVisible())) { // Если элемент не видимый
      continue; // Перейти к следующему элементу
    } // Проверка видимости элемента

    const options = dropdown.locator('option'); // Все варианты ответа(option) в элементе

    const optionsCount =
      await options.count(); // Счётчик вариантов ответа в элементе

    expect(optionsCount).toBeGreaterThan(0); // Проверка наличия вариантов ответа в элементе

    // Выбираем второй вариант

    if (optionsCount > 1) { // Если количество вариантов больше одного

      const value =
        await options.nth(1).getAttribute('value'); // Получение значения второго варианта

      if (value) { // Если полученное значение существует

        await dropdown.selectOption(value); // Выбрать вариант с этим значением

        expect(
          await dropdown.inputValue() 
        ).toBe(value); // Выбранное значение должно быть равно ожидаемому
      }
    }

    console.log(`Dropdown ${i} tested`); // "Элемент прошёл проверку!"
  }
});

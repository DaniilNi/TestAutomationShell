import { test, expect } from '@playwright/test';
import { TARGET_URL } from '../utils/env';

test('Form validation', async ({ page }) => {

  await page.goto(TARGET_URL); // Ожидание загрузки страницы

  const forms = page.locator('form'); // Все элементы "form" на странице

  const formsCount =
    await forms.count(); // Счётчик форм на странице

  console.log(`Forms found: ${formsCount}`); // Вывод количества форм

  for (let i = 0; i < formsCount; i++) { // Цикл обработки форм

    const form = forms.nth(i); // Получение индексов форм

    const requiredInputs =
      form.locator('[required]'); // Обнаружение всех обязательных элемент

    const requiredCount =
      await requiredInputs.count(); // Подсчёт всех этих элементов

    console.log(
      `Required fields: ${requiredCount}` // Вывод обязательных элементов формы
    );

    // Отправка пустой формы

    const submitButton =
      form.locator(`
        button[type="submit"],
        input[type="submit"]
      `).first(); // Поиск кнопки "submit"

    if (await submitButton.count() > 0) { // Если кнопка найдена

      await submitButton.click(); // Нажать кнопку "submit"

      // Проверяем HTML5 validation

      for (let j = 0; j < requiredCount; j++) { // Цикл обработки обязательных элементов

        const input =
          requiredInputs.nth(j); // Получение индексов элементов

        const isInvalid =
          await input.evaluate(el => // Проверка непосредственно в браузере
            !(el as HTMLInputElement) // Приведение элемента к типу HTMLInputElement
              .checkValidity() // Проверка ограничений поля
          ); // Проверка ответа на ввод неправильных данных

        expect(isInvalid)
          .toBeTruthy(); // Проверка реакции формы на попытку отправления обязательного элемента пустым
      }
    }

    console.log(`Form ${i} validated`); // "Форма прошла проверку!"
  }
});

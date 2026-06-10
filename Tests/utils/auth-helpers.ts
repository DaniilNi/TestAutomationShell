import { Page } from '@playwright/test';

export async function findLoginFields(page: Page) {

  const username = page.locator(`
    input[type="email"],
    input[name*="email"],
    input[name*="user"],
    input[type="text"]
  `).first();

  const password = page.locator(`
    input[type="password"]
  `).first();

  const submit = page.locator(`
    button[type="submit"],
    input[type="submit"],
    button:has-text("Login"),
    button:has-text("Sign in"),
    button:has-text("Войти")
  `).first();

  return {
    username,
    password,
    submit
  };
}
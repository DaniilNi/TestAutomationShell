import { Page, expect } from '@playwright/test';

export class UniversalLoginPage {

  constructor(private page: Page) {}

  async open(url: string) {

    await this.page.goto(url, {
      waitUntil: 'networkidle'
    });
  }

  async login(username: string, password: string) {

    const usernameInput = this.page.locator(
      `
      input[type="text"],
      input[type="email"],
      input[name*="user"],
      input[name*="email"]
      `
    ).first();

    const passwordInput = this.page.locator(
      'input[type="password"]'
    ).first();

    const loginButton = this.page.locator(
      `
      button[type="submit"],
      button:has-text("Login"),
      button:has-text("Sign in"),
      button:has-text("Войти")
      `
    ).first();

    await usernameInput.fill(username);

    await passwordInput.fill(password);

    await loginButton.click();
  }

  async checkLoginSuccess() {

    await this.page.waitForLoadState('networkidle');

    await expect(this.page).not.toHaveURL(/login/i);
  }
}
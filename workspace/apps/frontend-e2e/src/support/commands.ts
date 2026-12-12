/// <reference types="cypress" />

// eslint-disable-next-line @typescript-eslint/no-namespace -- Cypress custom commands are typed by augmenting its global namespace
declare namespace Cypress {
  interface Chainable {
    /** Logs in through the login page; the session is cached per user. */
    login(email: string, password: string): Chainable<void>;
    loginAsAdmin(): Chainable<void>;
    /** Logs in as a contributor (teacher), creating the user through the admin API if needed. */
    loginAsContributor(): Chainable<void>;
  }
}

const ADMIN_EMAIL = () => Cypress.env('adminEmail') ?? 'admin@example.com';
const ADMIN_PASSWORD = () => Cypress.env('adminPassword') ?? 'Admin123!';
const CONTRIBUTOR_EMAIL = 'e2e-tanar@example.com';
const CONTRIBUTOR_PASSWORD = 'E2eTanar(!)1';

Cypress.Commands.add('login', (email: string, password: string) => {
  cy.session(email, () => {
    cy.visit('/login');
    cy.get('#name').type(email);
    cy.get('#password').type(password, { log: false });
    cy.get('form').contains('button', 'Bejelentkezés').click();
    cy.location('pathname').should('eq', '/');
    cy.contains(email).should('be.visible');
  });
});

Cypress.Commands.add('loginAsAdmin', () => {
  cy.login(ADMIN_EMAIL(), ADMIN_PASSWORD());
});

Cypress.Commands.add('loginAsContributor', () => {
  cy.session(['contributor-setup', CONTRIBUTOR_EMAIL], () => {
    cy.request('POST', '/api/auth/login', { email: ADMIN_EMAIL(), password: ADMIN_PASSWORD() });
    cy.request({
      method: 'POST',
      url: '/api/user',
      body: { email: CONTRIBUTOR_EMAIL, password: CONTRIBUTOR_PASSWORD, firstName: 'E2E', lastName: 'Tanár', role: 'contributor' },
      failOnStatusCode: false, // already exists on reruns
    });
    cy.clearAllCookies();
  });
  cy.login(CONTRIBUTOR_EMAIL, CONTRIBUTOR_PASSWORD);
});

export {};

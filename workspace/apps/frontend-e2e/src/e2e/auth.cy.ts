describe('Bejelentkezés', () => {
  it('rossz jelszóra hibát jelez és nem enged be', () => {
    cy.visit('/login');
    cy.get('#name').type('admin@example.com');
    cy.get('#password').type('rossz-jelszo');
    cy.get('form').contains('button', 'Bejelentkezés').click();

    cy.contains('Sikertelen bejelentkezés').should('be.visible');
    cy.location('pathname').should('eq', '/login');
  });

  it('sikeres belépés után látszik a menü, kilépés után a belépés gomb', () => {
    cy.loginAsAdmin();
    cy.visit('/');

    cy.contains('a', 'Eredmények').should('be.visible');
    cy.contains('a', 'Nyelvvizsgák').should('be.visible');
    cy.contains('a', 'Felhasználók').should('be.visible');
    cy.contains('Aktuális tanév').should('be.visible');

    cy.contains('button', 'admin@example.com').click();
    cy.contains('Kijelentkezés').click();
    cy.contains('Bejelentkezés').should('be.visible');
    cy.contains('a', 'Eredmények').should('not.exist');
  });
});

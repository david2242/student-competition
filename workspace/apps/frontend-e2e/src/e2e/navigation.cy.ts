describe('Navigáció (admin)', () => {
  beforeEach(() => {
    cy.loginAsAdmin();
    cy.visit('/');
  });

  it('Eredmények: versenylista táblázattal', () => {
    cy.contains('a', 'Eredmények').click();
    cy.location('pathname').should('eq', '/competition');
    cy.contains('Versenyek').should('be.visible');
    cy.contains('Új verseny').should('be.visible');
    cy.get('[role="grid"], [role="treegrid"]').should('exist');
  });

  it('Nyelvvizsgák: lista az Osztály oszloppal', () => {
    cy.contains('a', 'Nyelvvizsgák').click();
    cy.location('pathname').should('eq', '/language-exams');
    cy.contains('Új nyelvvizsga').should('be.visible');
    cy.get('[role="columnheader"]').contains('Osztály').should('exist');
  });

  it('Felhasználók: az admin szerepel a listában', () => {
    cy.contains('a', 'Felhasználók').click();
    cy.location('pathname').should('eq', '/admin/users');
    cy.contains('td', 'admin@example.com').should('be.visible');
  });

  it('Profil és jelszócsere oldal elérhető a felhasználói menüből', () => {
    cy.contains('button', 'admin@example.com').click();
    cy.contains('Profil szerkesztése').click();
    cy.location('pathname').should('eq', '/profile');
    cy.contains('button', 'admin@example.com').click();
    cy.contains('Jelszó módosítása').click();
    cy.location('pathname').should('eq', '/change-password');
  });
});

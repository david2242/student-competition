const localToday = () => {
  const d = new Date();
  return `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}`;
};

describe('Nyelvvizsga rögzítése (tanárként)', () => {
  beforeEach(() => cy.loginAsContributor());

  it('új diák nyelvvizsgája elmenthető, és a diák osztályával jelenik meg', () => {
    const lastName = `Bodri${Date.now().toString().slice(-6)}`;

    cy.visit('/language-exams');
    cy.contains('Új nyelvvizsga').click();

    cy.get('app-student-search input').first().type(`${lastName} László`);
    cy.contains('Új diák felvétele').should('be.visible');
    cy.get('input[placeholder="Vezetéknév"]').should('have.value', lastName);
    cy.get('input[placeholder="Keresztnév"]').should('have.value', 'László');
    cy.contains('.dropdown-item', 'Új diák felvétele').find('select').eq(0).select('9. évfolyam');
    cy.contains('.dropdown-item', 'Új diák felvétele').find('select').eq(1).select('C osztály');
    cy.contains('button', 'Hozzáad').click();

    cy.get('#classYear').find('option:selected').should('contain.text', '9. évfolyam');
    cy.get('#classLetter').find('option:selected').should('contain.text', 'C');

    cy.get('#language').select('Francia');
    cy.get('#level').select('B2');
    cy.get('#type').select('Írásbeli');
    cy.get('#examBody').select('ORIGÓ');
    cy.get('#teacher').type('Leszkovszki Anna');
    cy.get('#date').type(localToday());
    cy.get('#date').blur();

    cy.contains('button', 'Mentés').click();

    cy.contains('A nyelvvizsga sikeresen rögzítve').should('be.visible');
    cy.location('pathname').should('match', /^\/language-exams\/\d+$/);
    cy.contains(`${lastName} László – 9. c`).should('be.visible');
  });

  it('tavalyi dátumot tanárként nem fogad el', () => {
    cy.visit('/language-exams/new');
    cy.get('#date').type('2019-10-15');
    cy.get('#date').blur();
    cy.get('#teacher').click();
    cy.contains('aktuális tanévben kell lennie').should('be.visible');
  });
});

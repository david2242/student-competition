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

    cy.get('#studentSearch').type(`${lastName} László`);
    cy.contains('Felvétel új tanulóként').should('be.visible');
    cy.get('#studentSearch-last').should('have.value', lastName);
    cy.get('#studentSearch-first').should('have.value', 'László');
    cy.contains('button', 'Felvétel').click();

    cy.contains(`${lastName} László`).should('be.visible');
    cy.contains('Új tanuló').should('be.visible');
    cy.get('#studentSearch').should('not.exist');

    cy.get('#classYear').select('9. évfolyam');
    cy.get('#classLetter').select('C');

    cy.get('#language').select('Francia');
    cy.get('#level').select('B2');
    cy.get('#type').select('Írásbeli');
    cy.get('#examBody').select('ORIGÓ');
    cy.get('#teacherId').select('Leszkovszki Anna'); // from the seeded teacher list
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
    cy.get('#teacherId').focus();
    cy.contains('aktuális tanévben kell lennie').should('be.visible');
  });
});

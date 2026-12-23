const localToday = () => {
  const d = new Date();
  return `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}`;
};

describe('Verseny rögzítése (tanárként)', () => {
  beforeEach(() => cy.loginAsContributor());

  it('új verseny új diákkal megjelenik a listában', () => {
    const suffix = Date.now().toString().slice(-6);
    const competitionName = `E2E verseny ${suffix}`;

    cy.visit('/competition');
    cy.contains('Új verseny').click();

    cy.get('#name').type(competitionName);

    cy.get('#participantSearch').type(`Teszt Elek${suffix}`);
    cy.contains('button', 'Új diák hozzáadása').click();
    cy.get('app-participant-form #lastName').should('have.value', 'Teszt');
    cy.get('app-participant-form #classYear').select('9. évfolyam');
    cy.get('app-participant-form #classLetter').select('A osztály');
    cy.contains('app-participant-form button', 'Hozzáadás').click();
    cy.contains('app-participant-list', `Elek${suffix}`).should('be.visible');

    cy.get('#location').type('Budapest');
    cy.contains('app-competition-list-field', 'Tantárgy / Téma').find('select').first().select('Matematika'); // from the seeded subject list
    cy.contains('button', 'Tanár hozzáadása').click();
    cy.contains('app-competition-list-field', 'Felkészítő tanár').find('select').first().select('Leszkovszki Anna');
    cy.get('#date').type(localToday());
    cy.get('#date').blur();
    cy.contains('h2', 'A verseny').click(); // click outside to close the date picker, as a user would
    cy.get('#level').select('Helyi');
    cy.get('#round').find('option').eq(1).then(opt => cy.get('#round').select(opt.text()));
    cy.contains('app-competition-list-field', 'Verseny formája').find('select').first().find('option').eq(1)
      .then(opt => cy.contains('app-competition-list-field', 'Verseny formája').find('select').first().select(opt.text()));
    cy.get('#position').type('1');

    cy.contains('button', 'Mentés').click();

    cy.contains('A verseny sikeresen létrehozva').should('be.visible');
    cy.location('pathname').should('eq', '/competition');
    cy.contains('[role="gridcell"]', competitionName).should('be.visible');
  });
});

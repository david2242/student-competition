import { ComponentFixture, TestBed, fakeAsync, tick } from '@angular/core/testing';
import { By } from '@angular/platform-browser';
import { of, throwError } from 'rxjs';
import { ReferenceListEditorComponent } from './reference-list-editor.component';
import { ReferenceListService } from '@/app/services/reference-list.service';
import { NotificationService } from '@/app/services/notification.service';
import { ReferenceItem } from '@/app/models/reference-item.model';

const items: ReferenceItem[] = [
  { id: 1, name: 'Albert Judit', isArchived: false },
  { id: 2, name: 'Tóth Gabriella', isArchived: false },
  { id: 3, name: 'Régi Tanár', isArchived: true },
];

describe('ReferenceListEditorComponent', () => {
  let fixture: ComponentFixture<ReferenceListEditorComponent>;
  let service: Record<'getAll' | 'add' | 'rename' | 'archive' | 'restore', jest.Mock>;

  const all = (selector: string): HTMLElement[] =>
    fixture.debugElement.queryAll(By.css(selector)).map(d => d.nativeElement);
  const el = (selector: string): HTMLElement | null => all(selector)[0] ?? null;

  const settle = () => {
    tick();
    fixture.detectChanges();
    tick();
    fixture.detectChanges();
  };

  const type = (selector: string, value: string) => {
    const input = el(selector) as HTMLInputElement;
    input.value = value;
    input.dispatchEvent(new Event('input'));
  };

  beforeEach(async () => {
    service = {
      getAll: jest.fn().mockReturnValue(of(items)),
      add: jest.fn().mockReturnValue(of({ id: 4, name: 'Kiss Anna', isArchived: false })),
      rename: jest.fn().mockReturnValue(of({ id: 1, name: 'Albert-Kovács Judit', isArchived: false })),
      archive: jest.fn().mockReturnValue(of({ ...items[0], isArchived: true })),
      restore: jest.fn().mockReturnValue(of({ ...items[2], isArchived: false })),
    };
    await TestBed.configureTestingModule({
      imports: [ReferenceListEditorComponent],
      providers: [
        { provide: ReferenceListService, useValue: service },
        { provide: NotificationService, useValue: { success: jest.fn(), error: jest.fn() } },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(ReferenceListEditorComponent);
    fixture.componentInstance.kind = 'teachers';
    fixture.componentInstance.texts = { singular: 'tanár', addPlaceholder: 'pl. Kiss Anna' };
    fixture.detectChanges();
  });

  it('loads archived entries too, and shows only the active ones by default', fakeAsync(() => {
    settle();

    expect(service.getAll).toHaveBeenCalledWith('teachers', true);
    expect(all('[data-test="reference-item"]').map(li => li.textContent)).toEqual([
      expect.stringContaining('Albert Judit'),
      expect.stringContaining('Tóth Gabriella'),
    ]);
    expect(el('[data-test="reference-archived-list"]')).toBeNull();
  }));

  it('shows archived entries with a restore button when asked', fakeAsync(() => {
    settle();
    (el('[data-test="reference-show-archived"]') as HTMLInputElement).click();
    settle();

    expect(el('[data-test="reference-archived-list"]')?.textContent).toContain('Régi Tanár');
    (el('[data-test="reference-restore"]') as HTMLButtonElement).click();
    settle();

    expect(service.restore).toHaveBeenCalledWith('teachers', 3);
  }));

  it('adds a new entry and reloads the list', fakeAsync(() => {
    settle();
    type('[data-test="reference-new-name"]', 'Kiss Anna');
    (el('[data-test="reference-add"]') as HTMLButtonElement).click();
    settle();

    expect(service.add).toHaveBeenCalledWith('teachers', 'Kiss Anna');
    expect(service.getAll).toHaveBeenCalledTimes(2);
  }));

  it('does not send an empty name', fakeAsync(() => {
    settle();
    (el('[data-test="reference-add"]') as HTMLButtonElement).click();
    settle();

    expect(service.add).not.toHaveBeenCalled();
    expect(el('[data-test="reference-add-error"]')?.textContent).toContain('Adja meg a nevet');
  }));

  it('shows the server message under the field for a duplicate', fakeAsync(() => {
    service.add.mockReturnValue(throwError(() => new Error('Már van ilyen nevű tanár: Albert Judit')));
    settle();
    type('[data-test="reference-new-name"]', 'albert judit');
    (el('[data-test="reference-add"]') as HTMLButtonElement).click();
    settle();

    expect(el('[data-test="reference-add-error"]')?.textContent).toContain('Már van ilyen nevű tanár');
  }));

  it('renames an entry', fakeAsync(() => {
    settle();
    (el('[data-test="reference-rename"]') as HTMLButtonElement).click();
    settle();
    type('[data-test="reference-edit-name"]', 'Albert-Kovács Judit');
    (el('[data-test="reference-save"]') as HTMLButtonElement).click();
    settle();

    expect(service.rename).toHaveBeenCalledWith('teachers', 1, 'Albert-Kovács Judit');
  }));

  it('archives an entry after confirmation', fakeAsync(() => {
    jest.spyOn(window, 'confirm').mockReturnValue(true);
    settle();
    (el('[data-test="reference-archive"]') as HTMLButtonElement).click();
    settle();

    expect(service.archive).toHaveBeenCalledWith('teachers', 1);
  }));

  it('does not archive when the confirmation is declined', fakeAsync(() => {
    jest.spyOn(window, 'confirm').mockReturnValue(false);
    settle();
    (el('[data-test="reference-archive"]') as HTMLButtonElement).click();
    settle();

    expect(service.archive).not.toHaveBeenCalled();
  }));
});

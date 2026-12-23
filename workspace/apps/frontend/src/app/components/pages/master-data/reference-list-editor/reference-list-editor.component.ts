import { Component, Input, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { firstValueFrom } from 'rxjs';
import { ReferenceItem, ReferenceListKind } from '@/app/models/reference-item.model';
import { ReferenceListService } from '@/app/services/reference-list.service';
import { NotificationService } from '@/app/services/notification.service';

/** Wording that differs between the subject and the teacher list. */
export interface ReferenceListTexts {
  /** Lower case, for sentences: "tantárgy", "tanár". */
  singular: string;
  addPlaceholder: string;
}

/** Add, rename, archive and restore the entries of one list. Nothing is ever deleted. */
@Component({
  selector: 'app-reference-list-editor',
  standalone: true,
  imports: [FormsModule],
  templateUrl: './reference-list-editor.component.html',
  styleUrl: './reference-list-editor.component.css'
})
export class ReferenceListEditorComponent implements OnInit {
  @Input({ required: true }) kind!: ReferenceListKind;
  @Input({ required: true }) texts!: ReferenceListTexts;

  private service = inject(ReferenceListService);
  private notification = inject(NotificationService);

  items: ReferenceItem[] = [];
  isLoading = false;
  showArchived = false;

  newName = '';
  addError = '';

  editingId: number | null = null;
  editName = '';
  editError = '';

  get active(): ReferenceItem[] {
    return this.items.filter(i => !i.isArchived);
  }

  get archived(): ReferenceItem[] {
    return this.items.filter(i => i.isArchived);
  }

  async ngOnInit(): Promise<void> {
    await this.load();
  }

  async add(): Promise<void> {
    this.addError = '';
    if (!this.newName.trim()) {
      this.addError = 'Adja meg a nevet.';
      return;
    }
    try {
      const item = await firstValueFrom(this.service.add(this.kind, this.newName));
      this.newName = '';
      this.notification.success(`Felvéve: ${item.name}`);
      await this.load();
    } catch (error) {
      this.addError = messageOf(error);
    }
  }

  startRename(item: ReferenceItem): void {
    this.editingId = item.id;
    this.editName = item.name;
    this.editError = '';
  }

  cancelRename(): void {
    this.editingId = null;
    this.editError = '';
  }

  async saveRename(item: ReferenceItem): Promise<void> {
    this.editError = '';
    if (!this.editName.trim()) {
      this.editError = 'Adja meg a nevet.';
      return;
    }
    try {
      const renamed = await firstValueFrom(this.service.rename(this.kind, item.id, this.editName));
      this.editingId = null;
      this.notification.success(`Átnevezve: ${renamed.name}`);
      await this.load();
    } catch (error) {
      this.editError = messageOf(error);
    }
  }

  async archive(item: ReferenceItem): Promise<void> {
    const question = `Archiválja: ${item.name}?\n\nA korábbi versenyeken és nyelvvizsgákon megmarad, ` +
      `de új bejegyzéshez nem lesz választható. Később visszaállítható.`;
    if (!confirm(question)) return;
    await this.run(() => this.service.archive(this.kind, item.id), `Archiválva: ${item.name}`);
  }

  async restore(item: ReferenceItem): Promise<void> {
    await this.run(() => this.service.restore(this.kind, item.id), `Visszaállítva: ${item.name}`);
  }

  private async run(action: () => ReturnType<ReferenceListService['archive']>, success: string): Promise<void> {
    try {
      await firstValueFrom(action());
      this.notification.success(success);
      await this.load();
    } catch (error) {
      this.notification.error(messageOf(error));
    }
  }

  private async load(): Promise<void> {
    this.isLoading = true;
    try {
      this.items = await firstValueFrom(this.service.getAll(this.kind, true));
    } catch (error) {
      this.notification.error(`Nem sikerült betölteni a listát: ${messageOf(error)}`);
    } finally {
      this.isLoading = false;
    }
  }
}

function messageOf(error: unknown): string {
  return error instanceof Error ? error.message : 'Ismeretlen hiba történt.';
}

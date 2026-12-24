import { Component } from '@angular/core';
import { ReferenceListKind } from '@/app/models/reference-item.model';
import { ReferenceListEditorComponent, ReferenceListTexts } from './reference-list-editor/reference-list-editor.component';

interface Tab {
  kind: ReferenceListKind;
  title: string;
  texts: ReferenceListTexts;
}

/** Admin page for the subject and teacher lists the editors pick from. */
@Component({
  selector: 'app-master-data',
  standalone: true,
  imports: [ReferenceListEditorComponent],
  templateUrl: './master-data.component.html'
})
export class MasterDataComponent {
  readonly tabs: Tab[] = [
    { kind: 'subjects', title: 'Tantárgyak', texts: { singular: 'tantárgy', addPlaceholder: 'pl. Matematika' } },
    { kind: 'teachers', title: 'Tanárok', texts: { singular: 'tanár', addPlaceholder: 'pl. Kiss Anna' } },
  ];

  selected: ReferenceListKind = 'subjects';
}

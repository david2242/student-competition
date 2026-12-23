import { Component, EventEmitter, OnInit, Output, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { CompetitionSearchParams } from '@/app/services/competition.service';
import { Level, Round } from '@/app/models/competition.model';
import { COMPETITION_TRANSLATIONS } from '@/app/translations/competition.translations';
import { ReferenceItem } from '@/app/models/reference-item.model';
import { ReferenceListService } from '@/app/services/reference-list.service';

@Component({
  selector: 'app-competition-search-panel',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './competition-search-panel.component.html',
})
export class CompetitionSearchPanelComponent implements OnInit {
  @Output() searchSubmit = new EventEmitter<CompetitionSearchParams>();
  @Output() resetFilters = new EventEmitter<void>();

  isExpanded = false;

  filters: CompetitionSearchParams = {};

  /** Archived entries included: old competitions must stay findable by them. */
  subjects: ReferenceItem[] = [];
  teachers: ReferenceItem[] = [];

  private referenceLists = inject(ReferenceListService);

  ngOnInit(): void {
    this.referenceLists.getAll('subjects', true).subscribe(items => this.subjects = items);
    this.referenceLists.getAll('teachers', true).subscribe(items => this.teachers = items);
  }

  levels = Object.values(Level).map(value => ({
    value,
    label: COMPETITION_TRANSLATIONS.level[value as Level] ?? value,
  }));

  rounds = Object.values(Round).map(value => ({
    value,
    label: COMPETITION_TRANSLATIONS.round[value as Round] ?? value,
  }));

  onSearch() {
    this.searchSubmit.emit({ ...this.filters });
  }

  onReset() {
    this.filters = {};
    this.resetFilters.emit();
  }

  toggle() {
    this.isExpanded = !this.isExpanded;
  }
}

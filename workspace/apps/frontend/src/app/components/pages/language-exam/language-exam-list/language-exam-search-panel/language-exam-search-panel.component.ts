import { Component, EventEmitter, OnInit, Output, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { LanguageExamSearchParams } from '@/app/services/language-exam.service';
import { EXAM_LANGUAGES, EXAM_LEVELS, EXAM_TYPES, EXAM_BODIES } from '@/app/models/language-exam.model';
import { ReferenceItem } from '@/app/models/reference-item.model';
import { ReferenceListService } from '@/app/services/reference-list.service';

@Component({
  selector: 'app-language-exam-search-panel',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './language-exam-search-panel.component.html',
})
export class LanguageExamSearchPanelComponent implements OnInit {
  @Output() searchSubmit = new EventEmitter<LanguageExamSearchParams>();
  @Output() resetFilters = new EventEmitter<void>();

  isExpanded = false;
  filters: LanguageExamSearchParams = {};

  languages = EXAM_LANGUAGES;
  levels = EXAM_LEVELS;
  types = EXAM_TYPES;
  examBodies = EXAM_BODIES;

  /** Archived teachers included: old exams must stay findable by them. */
  teachers: ReferenceItem[] = [];

  private referenceLists = inject(ReferenceListService);

  ngOnInit(): void {
    this.referenceLists.getAll('teachers', true).subscribe(items => this.teachers = items);
  }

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

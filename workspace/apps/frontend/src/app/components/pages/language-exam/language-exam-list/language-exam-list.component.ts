import { Component, inject, OnInit } from '@angular/core';
import { formatClass } from '@/app/models/school-class';
import { psgGridTheme, PSG_DEFAULT_COL_DEF, PSG_GRID_LOCALE_TEXT } from '@/app/components/shared/grid/psg-grid';
import { formatHuDate } from '@/app/components/shared/date/hu-date';
import { CommonModule } from '@angular/common';
import { Router, RouterLink } from '@angular/router';
import { LanguageExamService, LanguageExamSearchParams } from '@/app/services/language-exam.service';
import { LanguageExam } from '@/app/models/language-exam.model';
import { NotificationService } from '@/app/services/notification.service';
import { AuthService } from '@/app/services/auth.service';
import { LanguageExamSearchPanelComponent } from './language-exam-search-panel/language-exam-search-panel.component';
import { AgGridAngular } from 'ag-grid-angular';
import type { ColDef, RowClickedEvent } from 'ag-grid-community';
import {
  ModuleRegistry,
  ClientSideRowModelModule,
  ColumnAutoSizeModule,
  NumberFilterModule,
  PaginationModule,
  QuickFilterModule,
  RowSelectionModule,
  TextFilterModule,
  ValidationModule,
  RowStyleModule
} from 'ag-grid-community';

ModuleRegistry.registerModules([
  ClientSideRowModelModule,
  ColumnAutoSizeModule,
  NumberFilterModule,
  PaginationModule,
  QuickFilterModule,
  RowSelectionModule,
  TextFilterModule,
  ValidationModule,
  RowStyleModule,
]);

@Component({
  selector: 'app-language-exam-list',
  standalone: true,
  imports: [CommonModule, RouterLink, AgGridAngular, LanguageExamSearchPanelComponent],
  templateUrl: './language-exam-list.component.html',
  styleUrl: './language-exam-list.component.css',
})
export class LanguageExamListComponent implements OnInit {
  private service = inject(LanguageExamService);
  private router = inject(Router);
  private notification = inject(NotificationService);
  authService = inject(AuthService);

  rowData?: LanguageExam[];
  hasActiveFilters = false;

  colDefs: ColDef[] = [
    { field: 'id', headerName: '#', minWidth: 70, width: 70, filter: false },
    {
      field: 'student',
      headerName: 'Tanuló',
      flex: 2,
      minWidth: 200,
      valueGetter: (p) => `${p.data.studentLastName} ${p.data.studentFirstName}`,
    },
    {
      field: 'class',
      headerName: 'Osztály',
      width: 120,
      valueGetter: (p) => formatClass(p.data.classYear, p.data.classLetter),
    },
    { field: 'language', headerName: 'Nyelv', flex: 1 },
    { field: 'level', headerName: 'Szint', width: 100 },
    { field: 'type', headerName: 'Típus', flex: 1 },
    { field: 'examBody', headerName: 'Vizsgaszervező', flex: 1, minWidth: 160 },
    { field: 'teacher', headerName: 'Tanár', flex: 1.5, minWidth: 160, valueGetter: (p) => p.data.teacher?.name ?? '' },
    {
      field: 'date',
      headerName: 'Dátum',
      width: 165,
      minWidth: 165,
      valueGetter: (p) => p.data.date ? p.data.date.toString() : '',
      valueFormatter: (p) => formatHuDate(p.value),
    },
  ];

  readonly gridTheme = psgGridTheme;
  readonly localeText = PSG_GRID_LOCALE_TEXT;

  defaultColDef: ColDef<LanguageExam> = {
    ...PSG_DEFAULT_COL_DEF,
    minWidth: 100,
  };

  ngOnInit(): void {
    this.loadAll();
  }

  private loadAll(): void {
    this.service.getAll().subscribe({
      next: (response) => {
        this.rowData = Array.isArray(response) ? response : [];
      },
      error: () => {
        this.notification.error('Nem sikerült betölteni a nyelvvizsgákat!');
        this.rowData = [];
      }
    });
  }

  onSearch(params: LanguageExamSearchParams): void {
    this.hasActiveFilters = true;
    this.service.search(params).subscribe({
      next: (response) => {
        this.rowData = Array.isArray(response) ? response : [];
      },
      error: () => {
        this.notification.error('Nem sikerült a keresés!');
        this.rowData = [];
      }
    });
  }

  onReset(): void {
    this.hasActiveFilters = false;
    this.loadAll();
  }

  onRowClicked(event: RowClickedEvent<LanguageExam>): void {
    this.router.navigate(['language-exams', event.data?.id]);
  }

  getRowClass = (params: any): string | string[] | undefined => {
    const exam = params.data as LanguageExam;
    const currentUser = this.authService.$currentUser.value;
    if (currentUser && exam?.creatorId === currentUser.id) {
      return 'tinted';
    }
    return undefined;
  };
}

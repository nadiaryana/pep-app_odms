import { HttpClient, HttpHeaders } from '@angular/common/http';
import { Component, OnInit, OnDestroy, ViewChild, Inject } from '@angular/core';
import { MatPaginator, MatSort, MatDialog, MatSnackBar, MatDialogRef, MAT_DIALOG_DATA } from '@angular/material';
import { MatTableDataSource } from '@angular/material/table';
import { merge, Observable, of as observableOf, Subscription } from 'rxjs';
import { catchError, map, startWith, switchMap, debounceTime } from 'rxjs/operators';
import { FormControl } from '@angular/forms';
import { Router, ActivatedRoute } from '@angular/router';
import { SelectionModel } from '@angular/cdk/collections';

import { PeRigVisitService } from './pe-rig-visit.service';
import { PeRigVisit } from './pe-rig-visit';
import { SnackbarService, SnackbarApi } from '../../snackbar.service';
import { PePermissionService } from '../pe-permission.service';
import { TitleService } from '../../navigation/title/title.service';
import { xFilterService } from '../../xfilter/xfilter.component';
import { CommonService } from '../../common.service';

type PeRigVisitRow = PeRigVisit & {
  isEdit?: boolean;
  _backup?: Partial<PeRigVisit>;
};

@Component({
  selector: 'pe-rig-visit-list',
  templateUrl: './pe-rig-visit-list.component.html',
  styleUrls: ['./pe-rig-visit.scss']
})
export class PeRigVisitListComponent implements OnInit, OnDestroy {

  displayedColumns: string[] = [
    'select', 'well', 'install_date', 'off_date', 'lifting', 'type', 'downhole', 'IsRodRotator',
    'pumping_size', 'cap', 'off_days', 'lifetime', 'fig_curr_gross', 'fig_curr_net',
    'wc', 'pump_eff', 'intake', 'subm','remarks', 'rig_report',
    'sr_tigaperempat', 'sr_tujuhperlapan', 'sr_satu',
    'pprl', 'mprl', 'mprl_per_prl', 'pip', 'calc_pd',
    'fillage', 'spm', 'sl', 'rod_failure', 'at_tiga', 'at_tujuh', 'at_satu','action'
  ];
  filterColumns: string[] = [
    'well', 'install_date', 'off_date', 'lifting', 'type', 'downhole', 'IsRodRotator',
    'pumping_size', 'cap', 'off_days', 'lifetime', 'fig_curr_gross', 'fig_curr_net',
    'wc', 'pump_eff', 'intake', 'subm', 'remarks', 'rig_report',
    'sr_tigaperempat', 'sr_tujuhperlapan', 'sr_satu',
    'pprl', 'mprl', 'mprl_per_prl', 'pip', 'calc_pd',
    'fillage', 'spm', 'sl', 'rod_failure', 'at_tiga', 'at_tujuh', 'at_satu'
  ];

  well_xSelected: any[] = [];
  install_date_xSelected: any[] = [];
  off_date_xSelected: any[] = [];
  lifting_xSelected: any[] = [];
  type_xSelected: any[] = [];
  downhole_xSelected: any[] = [];
  IsRodRotator_xSelected: any[] = [];
  pumping_size_xSelected: any[] = [];
  cap_xSelected: any[] = [];
  off_days_xSelected: any[] = [];
  lifetime_xSelected: any[] = [];
  fig_curr_gross_xSelected: any[] = [];
  fig_curr_net_xSelected: any[] = [];
  wc_xSelected: any[] = [];
  pump_eff_xSelected: any[] = [];
  intake_xSelected: any[] = [];
  subm_xSelected: any[] = [];
  remarks_xSelected: any[] = [];
  rig_report_xSelected: any[] = [];
  sr_tigaperempat_xSelected: any[] = [];
  sr_tujuhperlapan_xSelected: any[] = [];
  sr_satu_xSelected: any[] = [];
  pprl_xSelected: any[] = [];
  mprl_xSelected: any[] = [];
  mprl_per_prl_xSelected: any[] = [];
  pip_xSelected: any[] = [];
  calc_pd_xSelected: any[] = [];
  fillage_xSelected: any[] = [];
  spm_xSelected: any[] = [];
  sl_xSelected: any[] = [];
  rod_failure_xSelected: any[] = [];
  at_tiga_xSelected: any[] = [];
  at_tujuh_xSelected: any[] = [];
  at_satu_xSelected: any[] = [];

  exampleDatabase: ExampleHttpDao | null;
  data: PeRigVisit[] = [];

  dataSource = new MatTableDataSource<any>(this.data);
  selection = new SelectionModel<any>(true, []);
  isEditing = false;

  resultsLength = 0;
  isLoadingResults = true;
  isRateLimitReached = false;
  submitting = false;

  @ViewChild(MatPaginator, { static: true }) paginator: MatPaginator;
  @ViewChild(MatSort, { static: true }) sort: MatSort;
  filterControl = new FormControl('');

  filterSubscription: Subscription;
  selectedSubscription: Subscription;
  listSubscription: Subscription;

  constructor(
    private http: HttpClient,
    private router: Router,
    public dialog: MatDialog,
    public snackBar: MatSnackBar,
    public snackbarService: SnackbarService,
    public pePermissionService: PePermissionService,
    private titleService: TitleService,
    private route: ActivatedRoute,
    private xfilterService: xFilterService,
    public commonService: CommonService,
    private service: PeRigVisitService
  ) {
    this.filterColumns.forEach(column => {
      this[column + '_xSelected'] = [];
    });
  }

  ngOnInit() {
    this.titleService.titleSource.next({
      title: 'Well Rig Visit History',
      icon: 'fact_check',
      breadcrumbs: [
        { label: 'Petroleum Engineering', routerLink: '' },
        { label: 'Rig Visit', routerLink: '' }
      ]
    });

    this.exampleDatabase = new ExampleHttpDao(this.http);

    this.sort.sortChange.subscribe(() => this.paginator.pageIndex = 0);

    this.filterSubscription = this.xfilterService.filter.subscribe(res => {
      if (res) this.getColumnValues(res);
    });

    this.selectedSubscription = this.xfilterService.selected.subscribe(res => {
      if (res && res['column']) {
        this[res['column'] + '_xSelected'] = res['selected'] || [];
      }
    });

    this.listSubscription = merge(
      this.sort.sortChange,
      this.paginator.page,
      this.filterControl.valueChanges.pipe(debounceTime(300)),
      this.xfilterService.selected
    ).pipe(
      startWith({}),
      switchMap(() => {
        this.isLoadingResults = true;
        const columnfilter = this.getColumnFilter();
        return this.exampleDatabase.getRepoIssues(
          this.sort.active,
          this.sort.direction,
          this.paginator.pageIndex,
          this.paginator.pageSize,
          this.filterControl.value,
          columnfilter
        );
      }),
      map(data => {
        this.isLoadingResults = false;
        this.isRateLimitReached = false;
        this.resultsLength = data.total_count;
        return data.items;
      }),
      catchError(() => {
        this.isLoadingResults = false;
        this.isRateLimitReached = true;
        return observableOf([]);
      })
    ).subscribe((data: PeRigVisit[]) => {
      this.data = data.map(d => ({ ...d, isEdit: false } as PeRigVisit));
      this.dataSource.data = data.map(item => ({ ...item, isEdit: false }));
      this.selection.clear();
    });
  }

  toDateInput(value: any): string {
    if (!value) return '';
    const date = new Date(value);
    if (isNaN(date.getTime())) return '';
    const year = date.getFullYear();
    const month = ('0' + (date.getMonth() + 1)).slice(-2);
    const day = ('0' + date.getDate()).slice(-2);
    return year + '-' + month + '-' + day;
  }

  edit(row: PeRigVisitRow) {
    row._backup = { ...row };
    row.install_date = this.toDateInput(row.install_date);
    row.off_date = this.toDateInput(row.off_date);
    row.isEdit = true;
  }

  /** Lifetime = selisih hari mutlak off date - install date. */
  updateRowLifetime(row: PeRigVisitRow) {
    const install = this.toUtcDay(row.install_date);
    const off = this.toUtcDay(row.off_date);
    row.lifetime = (install === null || off === null) ? null : Math.abs(Math.round((off - install) / 86400000));
  }

  /** Off days = selisih hari mutlak install date dengan off date terakhir pada sumur yang sama. */
  private calcOffDays(installDate: any, lastOffDate: any): number | null {
    const install = this.toUtcDay(installDate);
    const lastOff = this.toUtcDay(lastOffDate);
    if (install === null || lastOff === null) return null;
    return Math.abs(Math.round((install - lastOff) / 86400000));
  }

  private toUtcDay(value: any): number | null {
    if (!value) return null;
    if (typeof value === 'string' && /^\d{4}-\d{2}-\d{2}$/.test(value.trim())) {
      const parts = value.trim().split('-').map(Number);
      return Date.UTC(parts[0], parts[1] - 1, parts[2]);
    }
    const date = value instanceof Date ? value : new Date(value);
    if (isNaN(date.getTime())) return null;
    return Date.UTC(date.getFullYear(), date.getMonth(), date.getDate());
  }

  save(row: PeRigVisitRow) {
    this.updateRowLifetime(row);
    const payload: Partial<PeRigVisit> = { ...row };
    const backupData = { ...row._backup };

    delete (payload as any).isEdit;
    delete (payload as any)._backup;

    // Off days dihitung dari off date terakhir sumur yang sama (di luar baris ini)
    this.service.getLastOffDate(row.well, row._id).pipe(
      catchError(() => observableOf(null))
    ).subscribe(res => {
      const lastOffDate = res ? res.off_date : null;
      if (lastOffDate) {
        row.off_days = this.calcOffDays(row.install_date, lastOffDate);
        payload.off_days = row.off_days;
      }
      this.submitUpdate(row, payload, backupData);
    });
  }

  private submitUpdate(row: PeRigVisitRow, payload: Partial<PeRigVisit>, backupData: Partial<PeRigVisit>) {
    this.service.updateRigVisit(row._id, payload).subscribe({
      next: (res) => {
        row.isEdit = false;
        delete row._backup;

        const idx = this.dataSource.data.findIndex(d => d._id === row._id);
        if (idx !== -1) {
          this.dataSource.data[idx] = {
            ...this.dataSource.data[idx],
            ...payload,
            isEdit: false
          };
          this.dataSource.data = [...this.dataSource.data];
        }

        const dataIdx = this.data.findIndex(d => d._id === row._id);
        if (dataIdx !== -1) {
          this.data[dataIdx] = {
            ...this.data[dataIdx],
            ...(payload as any),
            isEdit: false
          } as PeRigVisit;
          this.data = [...this.data];
        }

        const snackBarRef = this.snackBar.open('Data berhasil diupdate', 'UNDO', {
          duration: 5000
        });

        snackBarRef.onAction().subscribe(() => {
          this.undoUpdate(row._id, backupData);
        });
      },
      error: (error) => {
        this.cancel(row);
        this.snackBar.open(error.message ? error.message : 'Gagal mengupdate data', 'Tutup', {
          duration: 5000
        });
      }
    });
  }

  undoUpdate(id: string, backupData: any) {
    const payload = { ...backupData };
    delete payload.isEdit;
    delete payload._backup;

    this.service.updateRigVisit(id, payload).subscribe({
      next: () => {
        const dataIdx = this.data.findIndex(d => d._id === id);
        if (dataIdx !== -1) {
          Object.keys(payload).forEach(key => {
            (this.data[dataIdx] as any)[key] = payload[key];
          });
          (this.data[dataIdx] as any).isEdit = false;
          delete (this.data[dataIdx] as any)._backup;
        }

        const dsIdx = this.dataSource.data.findIndex(d => d._id === id);
        if (dsIdx !== -1) {
          Object.keys(payload).forEach(key => {
            (this.dataSource.data[dsIdx] as any)[key] = payload[key];
          });
          (this.dataSource.data[dsIdx] as any).isEdit = false;
          delete (this.dataSource.data[dsIdx] as any)._backup;
        }

        this.data = [...this.data];
        this.dataSource.data = [...this.data];
        this.snackBar.open('Perubahan dibatalkan', 'Tutup', { duration: 3000 });
      },
      error: () => {
        this.snackBar.open('Gagal membatalkan perubahan', 'Tutup', { duration: 5000 });
      }
    });
  }

  cancel(row: PeRigVisitRow) {
    Object.assign(row, row._backup);
    delete row._backup;
    row.isEdit = false;
  }

  ngOnDestroy() {
    if (this.filterSubscription) this.filterSubscription.unsubscribe();
    if (this.selectedSubscription) this.selectedSubscription.unsubscribe();
    if (this.listSubscription) this.listSubscription.unsubscribe();
  }

  passPermission(path: String) {
    return this.pePermissionService.passPermission(path);
  }

  exportExcel() {
    const httpOption: any = {
      observe: 'response',
      headers: new HttpHeaders({
        'Content-Type': 'application/json'
      }),
      responseType: 'arraybuffer'
    };
    this.isLoadingResults = true;
    const columnfilter = this.getColumnFilter();

    this.exampleDatabase.getRepoIssues(
      this.sort.active,
      this.sort.direction,
      this.paginator.pageIndex,
      this.paginator.pageSize,
      this.filterControl.value,
      columnfilter,
      'excel',
      httpOption
    ).pipe(map((res: any) => {
      this.isLoadingResults = false;
      return {
        filename: 'RigVisit.xlsx',
        data: new Blob(
          [res['body']],
          { type: 'application/vnd.openxmlformats-officedocument.spreadsheetml.sheet' }
        ),
      };
    })).subscribe(res => {
      if (window.navigator.msSaveOrOpenBlob) {
        window.navigator.msSaveBlob(res.data, res.filename);
      } else {
        const link = window.URL.createObjectURL(res.data);
        const a = document.createElement('a');
        document.body.appendChild(a);
        a.setAttribute('style', 'display: none');
        a.href = link;
        a.download = res.filename;
        a.click();
        window.URL.revokeObjectURL(link);
        a.remove();
      }
    }, error => {
      this.isLoadingResults = false;
      this.snackbarService.status.next(new SnackbarApi(true, error['message'], 'dismiss'));
    });
  }

  getColumnValues(param: any) {
    const column = param['column'];
    const filter = param['filter'];
    const selected = param['selected'];
    const clear = param['clear'];
    const columnfilter = this.getColumnFilter();
    if (filter) columnfilter[column] = [filter];
    if (selected && selected.length > 0) columnfilter[column] = selected;
    if (clear) delete columnfilter[column];

    return this.exampleDatabase.getRepoIssues(
      this.sort.active,
      this.sort.direction,
      this.paginator.pageIndex,
      this.paginator.pageSize,
      this.filterControl.value,
      columnfilter,
      column
    ).subscribe(res => {
      this.xfilterService.updateItems({ column: column, items: res.items });
    });
  }

  getColumnFilter() {
    const columnfilter = {};
    this.filterColumns.forEach(column => {
      const selected = this[column + '_xSelected'];
      if (selected && selected.length) {
        columnfilter[column] = selected;
      }
    });
    return columnfilter;
  }

  isAllSelected() {
    const numSelected = this.selection.selected.length;
    const numRows = this.dataSource.data.length;
    return numSelected === numRows;
  }

  masterToggle() {
    this.isAllSelected() ?
      this.selection.clear() :
      this.dataSource.data.forEach(row => this.selection.select(row));
  }

  checkboxLabel(row?: any): string {
    if (!row) {
      return `${this.isAllSelected() ? 'select' : 'deselect'} all`;
    }
    return `${this.selection.isSelected(row) ? 'deselect' : 'select'} row ${row.well}`;
  }

  deleteSelected() {
    this.snackbarService.status.next(new SnackbarApi(false));

    const dialogRef = this.dialog.open(PeRigVisitDeleteDialogComponent, {
      width: '250px',
      data: this.selection.selected.length
    });

    dialogRef.afterClosed().subscribe(result => {
      if (result) {
        this.isLoadingResults = true;
        this.snackbarService.status.next(new SnackbarApi(false));
        this.http.request<any>('delete', '/api/pe/RigVisit', {
          headers: new HttpHeaders({
            'Content-Type': 'application/json'
          }),
          body: this.selection.selected.map<any>(s => s._id)
        }).subscribe(res => {
          this.isLoadingResults = false;
          this.snackbarService.status.next(new SnackbarApi(true, res['deleted_count'] + ' item(s) deleted successfully.', 'dismiss'));
          this.paginator._changePageSize(this.paginator.pageSize);
        },
        error => {
          this.isLoadingResults = false;
          this.snackbarService.status.next(new SnackbarApi(true, error['message'], 'dismiss'));
        });
      }
    });
  }
}

export interface PeRigVisitApi {
  items: PeRigVisit[];
  total_count: number;
}

export class ExampleHttpDao {
  constructor(private http: HttpClient) {}

  getRepoIssues(sort: string, order: string, page: number, pagesize: number = 50, filter: string, columnfilter: object, mode: string = '', httpOption: object = {}): Observable<PeRigVisitApi> {
    const params = {};
    if (sort != null) params['sort'] = sort;
    if (order != null) params['order'] = order;
    if (page != null) params['page'] = page.toString();
    if (pagesize != null) params['pagesize'] = pagesize.toString();
    if (filter != null) params['filter'] = filter;
    if (Object.keys(columnfilter).length > 0) params['columnfilter'] = JSON.stringify(columnfilter);
    if (mode != null) params['mode'] = mode;

    httpOption['params'] = params;

    return this.http.get<PeRigVisitApi>('/api/pe/RigVisit', httpOption);
  }
}

@Component({
  selector: 'app-rig-visit-delete-dialog',
  template: '<h1 mat-dialog-title>Confirm Delete</h1><div mat-dialog-content>  <p>Confirm delete {{data}} selected item ?</p></div><div mat-dialog-actions>  <button mat-button [mat-dialog-close]="1" >Yes</button> <button mat-button [mat-dialog-close]="0" cdkFocusInitial>No</button> </div>',
  styleUrls: ['./pe-rig-visit.scss']
})
export class PeRigVisitDeleteDialogComponent {

  constructor(
    public dialogRef: MatDialogRef<PeRigVisitDeleteDialogComponent>,
    @Inject(MAT_DIALOG_DATA) public data: number) {}

  onNoClick(): void {
    this.dialogRef.close();
  }

  onYesClick(): void {
    this.dialogRef.close();
  }
}

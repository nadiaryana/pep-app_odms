import { HttpHeaders } from '@angular/common/http';
import { Component, OnInit, OnDestroy, ViewChild, Inject } from '@angular/core';
import { MatPaginator, MatSort, MatDialog, MatSnackBar, MatDialogRef, MAT_DIALOG_DATA } from '@angular/material';
import { MatTableDataSource } from '@angular/material/table';
import { merge, Observable, of as observableOf, Subscription, Subject } from 'rxjs';
import { catchError, map, startWith, switchMap, debounceTime } from 'rxjs/operators';
import { FormControl } from '@angular/forms';
import { Router, ActivatedRoute } from "@angular/router";
import { SelectionModel } from '@angular/cdk/collections';
import { formatDate } from '@angular/common';

import { PeProdWaterfall, PeProdWaterfallKategori } from './pe-prod-waterfall';
import { PeProdWaterfallService } from './pe-prod-waterfall.service';
import { getWaterfallPeriodLabel, getWaterfallPeriodRanges, PeWaterfallPeriodMode } from './pe-waterfall-period';
import { SnackbarService, SnackbarApi } from '../../snackbar.service';
import { PePermissionService } from '../pe-permission.service';
import { TitleService } from '../../navigation/title/title.service';
import { xFilterService } from '../../xfilter/xfilter.component';
import { CommonService } from '../../common.service';

type PeProdWaterfallRow = PeProdWaterfall & {
  isEdit?: boolean;
  _backup?: Partial<PeProdWaterfall>;
};


type PeProdWaterfallTableRow = PeProdWaterfallRow & {
  isGroup?: boolean;
  label?: string;
  well_count?: number;
};

@Component({
  selector: 'pe-prod-waterfall-list',
  templateUrl: './pe-prod-waterfall-list.component.html',
  styleUrls: ['./pe-prod-waterfall.scss']
})
export class PeProdWaterfallListComponent implements OnInit, OnDestroy {

  activeTab: 'weekly' | 'daily' = 'weekly';
  private activeTabChange = new Subject<string>();

  displayedColumns: string[] = ["select",  "well", "delta_prod", "remarks", "action"];
  headerColumns1: string[] = ["select", "well", "delta_prod", "remarks", "action"];
  /** Kolom baris header kategori: label (menggabungkan select+kategori+well) + total delta. */
  groupColumns: string[] = ["group_label", "group_delta", "group_remarks", "group_action"];

  data: PeProdWaterfallRow[] = [];
  dataSource = new MatTableDataSource<any>(this.data);
  selection = new SelectionModel<PeProdWaterfallRow>(true, []);

  /** Total delta per kategori dari API (seluruh hasil filter, bukan hanya halaman aktif). */
  private categoryTotals: Map<string, number> = new Map();

  kategoriList: PeProdWaterfallKategori[] = [];
  private kategoriLabel: Map<string, string> = new Map();

  resultsLength = 0;
  isLoadingResults = true;
  isRateLimitReached = false;
  isEditing: boolean = false;

  totalDelta: number = 0;

  @ViewChild(MatPaginator, { static: true }) paginator: MatPaginator;
  @ViewChild(MatSort, { static: true }) sort: MatSort;

  // DATE PICKERS — Weekly
  weekly_start_dateControl = new FormControl(new Date(new Date(new Date().setDate(new Date().getDate() - 14)).setHours(0, 0, 0, 0))); //14 hari lalu (awal Week 1)
  weekly_start_dateInput = '';

  weekly_end_dateControl = new FormControl(new Date(new Date(new Date().setDate(new Date().getDate() - 8)).setHours(0, 0, 0, 0))); //8 hari lalu (akhir Week 1)
  weekly_end_dateInput = '';

  start_dateControl = new FormControl(new Date(new Date(new Date().setDate(new Date().getDate() - 7)).setHours(0, 0, 0, 0))); //7 hari lalu (awal Week 2)
  start_dateInput = '';

  end_dateControl = new FormControl(new Date(new Date(new Date().setDate(new Date().getDate() - 1)).setHours(0, 0, 0, 0))); //1 hari lalu / h-1 (akhir Week 2)
  end_dateInput = '';

  // DATE PICKERS — Daily
  daily1StartControl = new FormControl(
    new Date(new Date(new Date().setDate(new Date().getDate() - 2)).setHours(0, 0, 0, 0)));
  daily1StartInput: string = '';

  daily1EndControl = new FormControl(
    new Date(new Date(new Date().setDate(new Date().getDate() - 2)).setHours(0, 0, 0, 0)));
  daily1EndInput: string = '';

  daily2StartControl = new FormControl(
    new Date(new Date(new Date().setDate(new Date().getDate() - 1)).setHours(0, 0, 0, 0)));
  daily2StartInput: string = '';

  daily2EndControl = new FormControl(
    new Date(new Date(new Date().setDate(new Date().getDate() - 1)).setHours(0, 0, 0, 0)));
  daily2EndInput: string = '';

  filterControl = new FormControl('');

  kategoriFilter = new FormControl('');
  wellFilter = new FormControl('');
  delta_prodFilter = new FormControl('');
  remarksFilter = new FormControl('');

  kategori_xSelected = [];
  well_xSelected = [];
  delta_prod_xSelected = [];
  remarks_xSelected = [];

  private refresh = new Subject<void>();
  filterSubscription: Subscription;
  selectedSubscription: Subscription;
  listSubscription: Subscription;

  constructor(
    private router: Router,
    public dialog: MatDialog,
    public snackBar: MatSnackBar,
    private service: PeProdWaterfallService,
    public snackbarService: SnackbarService,
    public pePermissionService: PePermissionService,
    private titleService: TitleService,
    private route: ActivatedRoute,
    private xfilterService: xFilterService,
    public commonService: CommonService,
  ) { }

  ngOnInit() {

    this.titleService.titleSource.next({
      title: "Sangatta Production Monitoring",
      icon: "waterfall_chart",
      breadcrumbs: [
        { label: 'Petroleum Engineering', routerLink: '' },
        { label: 'Waterfall', routerLink: '' }
      ]
    });

    this.initDate();
    this.loadKategori();

    this.sort.sortChange.subscribe(() => this.paginator.pageIndex = 0);

    this.filterSubscription = this.xfilterService.filter.subscribe(res => {
      if (res) this.getColumnValues(res);
    })
    this.selectedSubscription = this.xfilterService.selected.subscribe(res => {
      if (!res) return;
      this[res["column"] + "_xSelected"] = res["selected"];
    })

    this.listSubscription = merge(
      this.sort.sortChange,
      this.paginator.page,
      this.filterControl.valueChanges.pipe(debounceTime(300)),
      this.activeTabChange,
      // Weekly
      this.start_dateControl.valueChanges.pipe(debounceTime(300)),
      this.end_dateControl.valueChanges.pipe(debounceTime(300)),
      this.weekly_start_dateControl.valueChanges.pipe(debounceTime(300)),
      this.weekly_end_dateControl.valueChanges.pipe(debounceTime(300)),

      // Daily
      this.daily1StartControl.valueChanges.pipe(debounceTime(300)),
      this.daily1EndControl.valueChanges.pipe(debounceTime(300)),
      this.daily2StartControl.valueChanges.pipe(debounceTime(300)),
      this.daily2EndControl.valueChanges.pipe(debounceTime(300)),

      this.kategoriFilter.valueChanges.pipe(debounceTime(300)),
      this.wellFilter.valueChanges.pipe(debounceTime(300)),
      this.delta_prodFilter.valueChanges.pipe(debounceTime(300)),
      this.remarksFilter.valueChanges.pipe(debounceTime(300)),
      this.xfilterService.selected,
      this.refresh,
    ).pipe(
      startWith({}),
      switchMap(() => {
        this.isLoadingResults = true;
        var columnfilter = this.getColumnFilter();
        const dates = this.getPeriodDates();
        return this.service.getRepoIssues(
          this.sort.active,
          this.sort.direction,
          this.paginator.pageIndex,
          this.paginator.pageSize,
          this.filterControl.value,
          columnfilter,
          "",
          dates.period1Start,
          dates.period1End,
          dates.period2Start,
          dates.period2End,
        );
      }),
      map(data => {
        this.isLoadingResults = false;
        this.isRateLimitReached = false;
        this.resultsLength = data.total_count;
        this.categoryTotals = new Map<string, number>();
        (data.categories || []).forEach(c => this.categoryTotals.set(c.kategori || "", this.toNumber(c.delta_prod)));
        return data.items;
      }),
      catchError(() => {
        this.isLoadingResults = false;
        this.isRateLimitReached = true;
        return observableOf([]);
      })
    ).subscribe((data: PeProdWaterfall[]) => {
      this.data = data.map(d => ({ ...d, isEdit: false }));
      this.renderRows();
      this.selection.clear();
    });
  }

  loadKategori() {
    this.service.getKategori().subscribe(res => {
      this.kategoriList = res;
      this.kategoriLabel.clear();
      res.forEach(k => this.kategoriLabel.set(k.code, k.label));
    });
  }

  /** Periode aktif; diwarisi dari halaman add bila ada. */
  /** Tanggal hari ini pada pukul 00:00 waktu lokal; dipakai agar cocok dengan tanggal data daily. */
  private startOfToday(): Date {
    var now = new Date();
    now.setHours(0, 0, 0, 0);
    return now;
  }

  private initDate() {
    this.activeTab = this.route.snapshot.queryParamMap.get('period_mode') === 'daily' ? 'daily' : 'weekly';

    const weeklyRanges = getWaterfallPeriodRanges('weekly', this.startOfToday());
    this.weekly_start_dateControl.setValue(weeklyRanges.period1Start, { emitEvent: false });
    this.weekly_end_dateControl.setValue(weeklyRanges.period1End, { emitEvent: false });
    this.start_dateControl.setValue(weeklyRanges.period2Start, { emitEvent: false });
    this.end_dateControl.setValue(weeklyRanges.period2End, { emitEvent: false });

    const dailyRanges = getWaterfallPeriodRanges('daily', this.startOfToday());
    this.daily1StartControl.setValue(dailyRanges.period1Start, { emitEvent: false });
    this.daily1EndControl.setValue(dailyRanges.period1End, { emitEvent: false });
    this.daily2StartControl.setValue(dailyRanges.period2Start, { emitEvent: false });
    this.daily2EndControl.setValue(dailyRanges.period2End, { emitEvent: false });

    const controls = this.getActiveDateControls();
    const queryDates = [
      this.route.snapshot.queryParamMap.get('start_date'),
      this.route.snapshot.queryParamMap.get('end_date'),
      this.route.snapshot.queryParamMap.get('period2_start_date'),
      this.route.snapshot.queryParamMap.get('period2_end_date')
    ];
    queryDates.forEach((value, index) => {
      if (value && !isNaN(Date.parse(value))) {
        const date = new Date(value);
        date.setHours(0, 0, 0, 0);
        controls[index].setValue(date, { emitEvent: false });
      }
    });

    this.updateDateInputs();
  }

  private getActiveDateControls(): FormControl[] {
    return this.activeTab === 'weekly'
      ? [this.weekly_start_dateControl, this.weekly_end_dateControl, this.start_dateControl, this.end_dateControl]
      : [this.daily1StartControl, this.daily1EndControl, this.daily2StartControl, this.daily2EndControl];
  }

  private getPeriodDates(): { period1Start: Date, period1End: Date, period2Start: Date, period2End: Date } {
    const controls = this.getActiveDateControls();
    return {
      period1Start: controls[0].value,
      period1End: controls[1].value,
      period2Start: controls[2].value,
      period2End: controls[3].value
    };
  }

  private updateDateInputs() {
    const fmt = (date: Date) => date ? formatDate(date, 'd MMM y', 'en-US') : '';
    this.weekly_start_dateInput = fmt(this.weekly_start_dateControl.value);
    this.weekly_end_dateInput = fmt(this.weekly_end_dateControl.value);
    this.start_dateInput = fmt(this.start_dateControl.value);
    this.end_dateInput = fmt(this.end_dateControl.value);
    this.daily1StartInput = fmt(this.daily1StartControl.value);
    this.daily1EndInput = fmt(this.daily1EndControl.value);
    this.daily2StartInput = fmt(this.daily2StartControl.value);
    this.daily2EndInput = fmt(this.daily2EndControl.value);
  }

  private pick(control: FormControl, evt: any): string {
    if (!evt.value) return "";
    const d = new Date(evt.value);
    d.setHours(0, 0, 0, 0);
    control.setValue(d);
    this.paginator.pageIndex = 0;
    return formatDate(d, 'd MMM y', 'en-US');
  }

  setActiveTab(tab: 'weekly' | 'daily') {
    if (this.activeTab === tab) return;
    this.activeTab = tab;
    this.paginator.pageIndex = 0;
    this.selection.clear();
    this.activeTabChange.next(tab);
  }

  weekly_start_dateChange(evt) {
    this.weekly_start_dateInput = this.pick(this.weekly_start_dateControl, evt);
  }

  weekly_end_dateChange(evt) {
    this.weekly_end_dateInput = this.pick(this.weekly_end_dateControl, evt);
  }

  start_dateChange(evt) {
    this.start_dateInput = this.pick(this.start_dateControl, evt);
  }

  end_dateChange(evt) {
    this.end_dateInput = this.pick(this.end_dateControl, evt);
  }

  daily1StartChange(evt) {
    this.daily1StartInput = this.pick(this.daily1StartControl, evt);
  }

  daily1EndChange(evt) {
    this.daily1EndInput = this.pick(this.daily1EndControl, evt);
  }

  daily2StartChange(evt) {
    this.daily2StartInput = this.pick(this.daily2StartControl, evt);
  }

  daily2EndChange(evt) {
    this.daily2EndInput = this.pick(this.daily2EndControl, evt);
  }

  get periodModeLabel(): string {
    const dates = this.getPeriodDates();
    return getWaterfallPeriodLabel(
      dates.period1Start,
      dates.period1End,
      dates.period2Start,
      dates.period2End
    );
  }

  /** Kode kategori singkat untuk ditampilkan pada baris data. */
  kategoriText(code: string): string {
    if (!code) return "(tanpa kategori)";
    return code;
  }

   /** Warna latar baris header kategori, tetap per kode kategori. */
  private readonly categoryBgMap: { [code: string]: string } = {
    A: '#a315ad', 
    B: '#021488', 
    C: '#f99a1e', 
    D: '#31b14f', 
    E: '#7d0d3c', 
    F: '#20c8de', 
  };

  categoryBgColor(code: string): string {
    return this.categoryBgMap[code] || '#eceff1'; // abu-abu jika tidak ada di mapping
  }

  /** Warna teks angka total pada baris header kategori. */
  categoryColor(code: string): string {
    return '#ffffff';
  }

  /** Baris tabel yang berupa data sumur (tanpa baris header kategori). */
  get dataRows(): PeProdWaterfallRow[] {
    return this.dataSource.data.filter(r => !r.isGroup) as PeProdWaterfallRow[];
  }

  isGroupRow(index: number, row: PeProdWaterfallTableRow): boolean {
    return !!row && !!row.isGroup;
  }


  isDataRow(index: number, row: PeProdWaterfallTableRow): boolean {
    return !row || !row.isGroup;
  }


  private renderRows() {
    var display: any[] = [];
    var groupKeys: string[] = [];
    var groups: PeProdWaterfallRow[][] = [];

    this.data.forEach(row => {
      var code = row.kategori || "";
      var index = groupKeys.indexOf(code);
      if (index == -1) {
        groupKeys.push(code);
        groups.push([]);
        index = groupKeys.length - 1;
      }
      groups[index].push(row);
    });

    var orderedGroups = groupKeys.map((code, index) => ({
      code: code,
      rows: groups[index]
    })).sort((a, b) => {
      if (!a.code) return 1;
      if (!b.code) return -1;
      return a.code.localeCompare(b.code);
    });

    orderedGroups.forEach(group => {
      var code = group.code;
      display.push({
        isGroup: true,
        kategori: code,
        label: this.kategoriLabel.get(code) || this.kategoriText(code),
        delta_prod: this.categoryTotal(code, group.rows),
        well_count: group.rows.length
      });
      group.rows.forEach(row => display.push(row));
    });

    this.dataSource.data = display;
    this.totalDelta = this.data.reduce((sum, d) => sum + this.toNumber(d.delta_prod), 0);
  }

  /** Total kategori dari API (seluruh hasil filter); fallback ke total baris yang tampil. */
  private categoryTotal(code: string, rows: PeProdWaterfallRow[]): number {
    if (this.categoryTotals.has(code)) return this.categoryTotals.get(code);
    return rows.reduce((sum, r) => sum + this.toNumber(r.delta_prod), 0);
  }

  /** Sesuaikan total kategori agar header tetap sinkron setelah baris diedit. */
  private shiftCategoryTotal(code: string, amount: number) {
    var key = code || "";
    this.categoryTotals.set(key, this.toNumber(this.categoryTotals.get(key)) + amount);
  }

  addRow() {
    const dates = this.getPeriodDates();
    this.router.navigate(['pe', 'waterfall', 'add'], {
      queryParams: {
        period_mode: this.activeTab,
        start_date: dates.period1Start.toISOString(),
        end_date: dates.period1End.toISOString(),
        period2_start_date: dates.period2Start.toISOString(),
        period2_end_date: dates.period2End.toISOString()
      }
    });
  }

  openChart() {
    const dates = this.getPeriodDates();
    this.router.navigate(['pe', 'waterfall', 'chart'], {
      queryParams: {
        period_mode: this.activeTab,
        start_date: dates.period1Start.toISOString(),
        end_date: dates.period1End.toISOString(),
        period2_start_date: dates.period2Start.toISOString(),
        period2_end_date: dates.period2End.toISOString()
      }
    });
  }

  edit(row: PeProdWaterfallRow) {
    row._backup = { ...row };
    row.isEdit = true;
    this.isEditing = true;
  }

  save(row: PeProdWaterfallRow) {
    const payload: Partial<PeProdWaterfall> = {
      kategori: row.kategori,
      well: row.well,
      delta_prod: this.toNumber(row.delta_prod),
      remarks: row.remarks
    };
    // Gunakan nilai sebelum edit untuk menyesuaikan total kategori setelah disimpan.
    const backupData = { ...row._backup };
    const prevKategori = backupData.kategori || "";
    const prevDelta = this.toNumber(backupData.delta_prod);

    this.service.update(row._id, payload).subscribe({
      next: (res) => {
        row.isEdit = false;
        this.isEditing = false;
        delete row._backup;

        const idx = this.data.findIndex(d => d._id === row._id);
        if (idx !== -1) {
          this.data[idx] = { ...this.data[idx], ...payload, isEdit: false };
          this.data = [...this.data];
        }
        // kategori/nilai bisa berubah: pindahkan nilainya lalu susun ulang grup
        this.shiftCategoryTotal(prevKategori, -prevDelta);
        this.shiftCategoryTotal(payload.kategori || "", this.toNumber(payload.delta_prod));
        this.renderRows();

        const snackBarRef = this.snackBar.open('Data berhasil diupdate', 'UNDO', { duration: 5000 });
        snackBarRef.onAction().subscribe(() => this.undoUpdate(row._id, backupData));
      },
      error: (error) => {
        this.cancel(row);
        this.snackBar.open(error.message ? error.message : 'Gagal mengupdate data', 'Tutup', { duration: 5000 });
      }
    });
  }

  undoUpdate(id: string, backupData: any) {
    const payload = { ...backupData };
    delete payload.isEdit;
    delete payload._backup;

    this.service.update(id, payload).subscribe({
      next: (res) => {
        this.refresh.next();
        this.snackBar.open('Perubahan dibatalkan', 'Tutup', { duration: 3000 });
      },
      error: (error) => {
        this.snackBar.open('Gagal membatalkan perubahan', 'Tutup', { duration: 5000 });
      }
    });
  }

  cancel(row: PeProdWaterfallRow) {
    Object.assign(row, row._backup);
    row.isEdit = false;
    delete row._backup;
    this.isEditing = false;
  }

  toNumber(val: any): number {
    if (val === null || val === undefined || val === '') return 0;
    return Number(val);
  }

  ngOnDestroy() {
    this.filterSubscription.unsubscribe();
    this.selectedSubscription.unsubscribe();
    this.listSubscription.unsubscribe();
    this.refresh.complete();
  }

  passPermission(path: String) {
    return this.pePermissionService.passPermission(path);
  }

  exportExcel() {

    const httpOption: Object = {
      observe: 'response',
      headers: new HttpHeaders({ 'Content-Type': 'application/json' }),
      responseType: 'arraybuffer'
    };
    this.isLoadingResults = true;
    var columnfilter = this.getColumnFilter();
    const dates = this.getPeriodDates();

    this.service.getRepoIssues(
      this.sort.active,
      this.sort.direction,
      this.paginator.pageIndex,
      this.paginator.pageSize,
      this.filterControl.value,
      columnfilter,
      "excel",
      dates.period1Start,
      dates.period1End,
      dates.period2Start,
      dates.period2End,
      httpOption
    ).pipe(map((res) => {
      this.isLoadingResults = false;
      return {
        filename: 'Waterfall.xlsx',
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
      console.log(error);
    }, () => {
      console.log('Completed file download.');
    });
  }

  getColumnValues(param: any) {
    var column = param["column"];
    var filter = param["filter"];
    var selected = param["selected"]
    var clear = param["clear"];
    var columnfilter = this.getColumnFilter();
    if (filter) columnfilter[column] = [filter];
    if (selected && selected.length > 0) columnfilter[column] = selected.map(s => "^" + s + "$");
    if (clear) delete columnfilter[column];

    const dates = this.getPeriodDates();
    return this.service.getRepoIssues(
      this.sort.active,
      this.sort.direction,
      this.paginator.pageIndex,
      this.paginator.pageSize,
      this.filterControl.value,
      columnfilter,
      column,
      dates.period1Start,
      dates.period1End,
      dates.period2Start,
      dates.period2End,
    ).pipe(map((res) => {
      return res;
    })).subscribe(res => {
      this.xfilterService.updateItems({ column: column, items: res.items });
    }, () => {

    });
  }

  getColumnFilter() {
    var columnfilter = {};
    if (this.kategori_xSelected.length) columnfilter["kategori"] = this.kategori_xSelected;
    if (this.well_xSelected.length) columnfilter["well"] = this.well_xSelected;
    if (this.delta_prod_xSelected.length) columnfilter["delta_prod"] = this.delta_prod_xSelected;
    if (this.remarks_xSelected.length) columnfilter["remarks"] = this.remarks_xSelected;
    return columnfilter;
  }

  /** Whether the number of selected elements matches the total number of rows. */
  isAllSelected() {
    const numSelected = this.selection.selected.length;
    const numRows = this.dataRows.length;
    return numRows > 0 && numSelected === numRows;
  }

  masterToggle() {
    this.isAllSelected() ?
      this.selection.clear() :
      this.dataRows.forEach(row => this.selection.select(row));
  }

  checkboxLabel(row?: any): string {
    if (!row) {
      return `${this.isAllSelected() ? 'select' : 'deselect'} all`;
    }
    return `${this.selection.isSelected(row) ? 'deselect' : 'select'} row ${row.well}`;
  }

  get totalSelectedDelta(): number {
    return this.selection.selected.reduce((sum, d) => sum + this.toNumber(d.delta_prod), 0);
  }

  deleteSelected() {
    this.snackbarService.status.next(new SnackbarApi(false));

    const dialogRef = this.dialog.open(PeProdWaterfallDeleteDialogComponent, {
      width: '250px',
      data: this.selection.selected.length
    });

    dialogRef.afterClosed().subscribe(result => {
      if (result) {
        this.isLoadingResults = true;
        this.snackbarService.status.next(new SnackbarApi(false));
        this.service.deleteSelected(this.selection.selected.map(s => s._id)).subscribe(res => {
          this.isLoadingResults = false;
          this.snackbarService.status.next(new SnackbarApi(true, res["deleted_count"] + " item(s) deleted successfully.", "dismiss"));
          this.paginator._changePageSize(this.paginator.pageSize);
        }, error => {
          this.isLoadingResults = false;
          this.snackbarService.status.next(new SnackbarApi(true, error['message'], "dismiss"));
        })
      }
    });
  }
}

@Component({
  selector: 'app-prod-waterfall-delete-dialog',
  template: '<h1 mat-dialog-title>Confirm Delete</h1><div mat-dialog-content>  <p>Confirm delete {{data}} selected item ?</p></div><div mat-dialog-actions>  <button mat-button [mat-dialog-close]="1" >Yes</button> <button mat-button [mat-dialog-close]="0" cdkFocusInitial>No</button> </div>',
  styleUrls: ['./pe-prod-waterfall.scss']
})
export class PeProdWaterfallDeleteDialogComponent {

  constructor(
    public dialogRef: MatDialogRef<PeProdWaterfallDeleteDialogComponent>,
    @Inject(MAT_DIALOG_DATA) public data: number) { }

  onNoClick(): void {
    this.dialogRef.close();
  }

  onYesClick(): void {
    this.dialogRef.close();
  }
}

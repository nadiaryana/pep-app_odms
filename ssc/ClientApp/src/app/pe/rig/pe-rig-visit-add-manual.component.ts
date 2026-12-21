import { Component, HostListener, OnInit } from '@angular/core';
import { FormBuilder, FormGroup, Validators, FormArray } from '@angular/forms';
import { Router } from '@angular/router';
import { Observable } from 'rxjs';

import { PeRigVisit } from './pe-rig-visit';
import { PeRigVisitService } from './pe-rig-visit.service';
import { SnackbarService, SnackbarApi } from '../../snackbar.service';
import { DialogService } from '../../dialog.service';
import { TitleService } from '../../navigation/title/title.service';

const NUMERIC_FIELDS = [
  'pumping_size', 'cap', 'off_days', 'lifetime', 'fig_curr_gross', 'fig_curr_net',
  'wc', 'pump_eff', 'intake', 'subm', 'sr_tigaperempat', 'sr_tujuhperlapan', 'sr_satu',
  'pprl', 'mprl', 'mprl_per_prl', 'pip', 'calc_pd', 'fillage', 'spm', 'sl',
  'at_tiga', 'at_tujuh', 'at_satu'
];

const DATE_FIELDS = ['install_date', 'off_date'];

@Component({
  selector: 'app-pe-rig-visit-add',
  templateUrl: './pe-rig-visit-add-manual.component.html',
  styleUrls: ['./pe-rig-visit.scss']
})
export class PeRigVisitAddManualComponent implements OnInit {

  isLoading = false;
  rigForm: FormGroup;
  wellList: string[] = [];
  wellSearch: string[] = [];
  lastOffDates: any[] = [];

  constructor(
    private formBuilder: FormBuilder,
    private router: Router,
    private snackbarService: SnackbarService,
    private dialogService: DialogService,
    private titleService: TitleService,
    private service: PeRigVisitService
  ) { }

  get items(): FormArray {
    return this.rigForm.get('items') as FormArray;
  }

  ngOnInit() {
    this.titleService.titleSource.next({
      title: 'Add Rig Visit',
      icon: 'add',
      breadcrumbs: [
        { label: 'Petroleum Engineering', routerLink: '' },
        { label: 'Rig Visit', routerLink: 'pe/rig' },
        { label: 'Add', routerLink: '' }
      ]
    });

    this.rigForm = this.formBuilder.group({
      items: this.formBuilder.array([this.createItemForm()])
    });

    this.lastOffDates = [null];
    this.loadWells();
  }

  loadWells() {
    this.service.getWells().subscribe(res => {
      this.wellList = (res && res.items) ? res.items : [];
    }, () => {
      this.wellList = [];
    });
  }

  wellOptionsFor(index: number): string[] {
    const keyword = (this.wellSearch[index] || '').trim().toLowerCase();
    if (!keyword) return this.wellList;
    return this.wellList.filter(w => w.toLowerCase().indexOf(keyword) >= 0);
  }

  onWellSearch(index: number, keyword: string) {
    this.wellSearch[index] = keyword;
  }

  onWellChange(index: number) {
    this.wellSearch[index] = '';
    this.lookupDaily(index);
    this.lookupLastOffDate(index);
  }

  createItemForm(): FormGroup {
    return this.formBuilder.group({
      well: ['', Validators.required],
      install_date: [''],
      off_date: [''],
      lifting: [''],
      type: [''],
      downhole: [''],
      IsRodRotator: [false],
      pumping_size: [''],
      cap: [''],
      off_days: [''],
      lifetime: [''],
      fig_curr_gross: [''],
      fig_curr_net: [''],
      wc: [''],
      pump_eff: [''],
      intake: [''],
      subm: [''],
      remarks: [''],
      rig_report: [''],
      sr_tigaperempat: [''],
      sr_tujuhperlapan: [''],
      sr_satu: [''],
      pprl: [''],
      mprl: [''],
      mprl_per_prl: [''],
      pip: [''],
      calc_pd: [''],
      fillage: [''],
      spm: [''],
      sl: [''],
      rod_failure: [''],
      at_tiga: [''],
      at_tujuh: [''],
      at_satu: ['']
    });
  }

  addRow() {
    this.items.push(this.createItemForm());
    this.lastOffDates.push(null);
  }

  removeRow(index: number) {
    if (this.items.length > 1) {
      this.items.removeAt(index);
      this.wellSearch.splice(index, 1);
      this.lastOffDates.splice(index, 1);
    }
  }

  calculateDerived(index: number) {
    const group = this.items.at(index) as FormGroup;
    const installDate = group.get('install_date').value;
    const offDate = group.get('off_date').value;
    group.get('lifetime').setValue(this.calcLifetime(installDate, offDate), { emitEvent: false });
    group.get('off_days').setValue(this.calcOffDays(installDate, this.lastOffDates[index]), { emitEvent: false });
  }

  // Lifetime = selisih hari mutlak off date - install date
  private calcLifetime(installDate: any, offDate: any): number | null {
    const install = this.toUtcDay(installDate);
    const off = this.toUtcDay(offDate);
    if (install === null || off === null) return null;
    return Math.abs(Math.round((off - install) / 86400000));
  }

  // Off days = selisih hari mutlak install date dengan off date terakhir pada sumur yang sama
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

  // Lifting & type diambil dari data daily terakhir untuk well ini
  lookupDaily(index: number) {
    const group = this.items.at(index) as FormGroup;
    const well = (group.get('well').value || '').trim();
    if (!well) return;

    this.service.getDaily(well).subscribe(res => {
      if (res && res.lifting != null) group.get('lifting').setValue(res.lifting);
      if (res && res.type != null) group.get('type').setValue(res.type);
    }, () => {
      // data daily tidak ditemukan -> biarkan field diisi manual
    });
  }

  // Off date terakhir pada sumur yang sama (data rig visit sebelumnya)
  lookupLastOffDate(index: number) {
    const group = this.items.at(index) as FormGroup;
    const well = (group.get('well').value || '').trim();
    this.lastOffDates[index] = null;
    if (!well) {
      this.calculateDerived(index);
      return;
    }

    const isCurrentWell = () => (group.get('well').value || '').trim() === well;
    this.service.getLastOffDate(well).subscribe(res => {
      if (!isCurrentWell()) return;
      this.lastOffDates[index] = (res && res.off_date) ? res.off_date : null;
      this.calculateDerived(index);
    }, () => {
      if (!isCurrentWell()) return;
      this.lastOffDates[index] = null;
      this.calculateDerived(index);
    });
  }

  onSave() {
    if (this.rigForm.invalid) return;
    this.isLoading = true;

    const payload = this.items.value.map((item, index) => this.normalizeItem(item, index));

    this.service.add(payload).subscribe(res => {
      this.isLoading = false;
      this.snackbarService.status.next(new SnackbarApi(true, 'Data berhasil disimpan!', 'dismiss'));
      this.rigForm.markAsPristine();
      this.router.navigateByUrl('/pe/rig/list');
    }, error => {
      this.isLoading = false;
      this.snackbarService.status.next(new SnackbarApi(true, error['message'] || 'Gagal menyimpan data', 'dismiss'));
    });
  }

  private normalizeItem(item: any, index: number): Partial<PeRigVisit> {
    const result: any = { ...item };
    NUMERIC_FIELDS.forEach(field => {
      result[field] = this.toNumberOrNull(item[field]);
    });
    DATE_FIELDS.forEach(field => {
      result[field] = this.toDateOrNull(item[field]);
    });
    result.lifetime = this.calcLifetime(item.install_date, item.off_date);
    result.off_days = this.calcOffDays(item.install_date, this.lastOffDates[index]);
    result.IsRodRotator = !!item.IsRodRotator;
    return result;
  }

  private toNumberOrNull(value: any): number | null {
    if (value === null || value === undefined || value === '') return null;
    const num = Number(value);
    return isNaN(num) ? null : num;
  }

  private toDateOrNull(value: any): string | null {
    if (!value) return null;
    if (value instanceof Date) return value.toISOString();
    return value;
  }

  backToList() {
    this.router.navigate(['pe', 'rig', 'list']);
  }

  canDeactivate(): Observable<boolean> | boolean {
    if (this.rigForm.pristine) {
      return true;
    }
    return this.dialogService.confirm('Discard changes?');
  }

  @HostListener('window:beforeunload', ['$event'])
  unloadNotification($event: any) {
    return this.rigForm.pristine;
  }
}

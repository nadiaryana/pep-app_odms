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
  templateUrl: './pe-rig-visit-add.component.html',
  styleUrls: ['./pe-rig-visit.scss']
})
export class PeRigVisitAddComponent implements OnInit {

  isLoading = false;
  rigForm: FormGroup;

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
  }

  removeRow(index: number) {
    if (this.items.length > 1) {
      this.items.removeAt(index);
    }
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

  onSave() {
    if (this.rigForm.invalid) return;
    this.isLoading = true;

    const payload = this.items.value.map(item => this.normalizeItem(item));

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

  private normalizeItem(item: any): Partial<PeRigVisit> {
    const result: any = { ...item };
    NUMERIC_FIELDS.forEach(field => {
      result[field] = this.toNumberOrNull(item[field]);
    });
    DATE_FIELDS.forEach(field => {
      result[field] = this.toDateOrNull(item[field]);
    });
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

import { Component, HostListener, OnInit } from '@angular/core';
import { FormBuilder, FormGroup, Validators } from '@angular/forms';
import { HttpClient } from '@angular/common/http';
import { ActivatedRoute, Router } from '@angular/router';
import { Observable } from 'rxjs';

import { SnackbarService, SnackbarApi } from '../../snackbar.service';
import { DialogService } from '../../dialog.service';
import { TitleService } from '../../navigation/title/title.service';

@Component({
  selector: 'app-actual-edit-opr',
  templateUrl: './pe-actual-edit-opr.component.html',
  styleUrls: ['./pe-actual.scss']
})
export class PeActualEditOprComponent implements OnInit {
  opsogForm: FormGroup;
  isLoading = false;
  isLoaded = false;

  constructor(
    private formBuilder: FormBuilder,
    private router: Router,
    private route: ActivatedRoute,
    private snackbarService: SnackbarService,
    private dialogService: DialogService,
    private titleService: TitleService,
    private http: HttpClient
  ) { }

  ngOnInit(): void {
    this.titleService.titleSource.next({
      title: 'Edit Actual Operation',
      icon: 'edit',
      breadcrumbs: [
        { label: 'Petroleum Engineering', routerLink: '' },
        { label: 'Actual', routerLink: 'pe/actual' },
        { label: 'Edit Actual Operation', routerLink: '' }
      ]
    });

    this.opsogForm = this.formBuilder.group({
      date: [{ value: null, disabled: true }, Validators.required],
      total_opr: [{ value: 0, disabled: true }],
      sgt_mgs: [null],
      sbr_opr: [null],
      bd_opr: [null]
    });
    ['sgt_mgs', 'sbr_opr', 'bd_opr'].forEach(field => {
      this.opsogForm.get(field).valueChanges.subscribe(() => this.updateTotalOpr());
    });

    const id = this.route.snapshot.paramMap.get('id');
    if (!id) {
      this.snackbarService.status.next(new SnackbarApi(true, 'ID data actual tidak ditemukan.', 'dismiss'));
      this.router.navigateByUrl('/pe/actual');
      return;
    }

    this.loadActual(id);
  }

  loadActual(id: string): void {
    this.isLoading = true;
    this.http.get<any>(`/api/pe/actual/${id}`).subscribe(res => {
      this.isLoading = false;
      const actual = res && res.item && res.item.length ? res.item[0] : null;
      if (!actual || !actual.date) {
        this.snackbarService.status.next(new SnackbarApi(true, 'Data actual atau tanggalnya tidak ditemukan.', 'dismiss'));
        this.router.navigateByUrl('/pe/actual');
        return;
      }

      this.opsogForm.patchValue({
        date: new Date(actual.date),
        total_opr: actual.total_opr,
        sgt_mgs: actual.sgt_mgs,
        sbr_opr: actual.sbr_nsop,
        bd_opr: actual.bd
      }, { emitEvent: false });
      this.opsogForm.markAsPristine();
      this.isLoaded = true;
    }, error => {
      this.isLoading = false;
      const message = error && error.error && error.error.message
        ? error.error.message
        : (error && error.message ? error.message : 'Gagal memuat data actual.');
      this.snackbarService.status.next(new SnackbarApi(true, message, 'dismiss'));
    });
  }

  updateTotalOpr(): void {
    const sgtMgs = parseFloat(this.opsogForm.get('sgt_mgs').value) || 0;
    const sbrOpr = parseFloat(this.opsogForm.get('sbr_opr').value) || 0;
    const bdOpr = parseFloat(this.opsogForm.get('bd_opr').value) || 0;
    this.opsogForm.get('total_opr').setValue(sgtMgs + sbrOpr + bdOpr, { emitEvent: false });
  }

  canDeactivate(): Observable<boolean> | boolean {
    if (this.opsogForm.pristine) {
      return true;
    }
    return this.dialogService.confirm('Discard changes?');
  }

  onSaveActualOpr(): void {
    if (!this.isLoaded || this.opsogForm.invalid) {
      this.opsogForm.markAllAsTouched();
      return;
    }

    const value = this.opsogForm.getRawValue();
    const params = {
      actuals: [{
        date: value.date,
        total_opr: value.total_opr,
        sgt_mgs: value.sgt_mgs,
        sbr_nsop: value.sbr_opr,
        bd: value.bd_opr
      }]
    };

    this.isLoading = true;
    this.http.post('/api/pe/actual', params).subscribe(() => {
      this.isLoading = false;
      this.snackbarService.status.next(new SnackbarApi(true, 'Data berhasil diperbarui.', 'dismiss'));
      this.opsogForm.markAsPristine();
      this.router.navigateByUrl('/pe/actual');
    }, error => {
      this.isLoading = false;
      const message = error && error.error && error.error.message
        ? error.error.message
        : (error && error.message ? error.message : 'Gagal memperbarui data actual.');
      this.snackbarService.status.next(new SnackbarApi(true, message, 'dismiss'));
    });
  }

  @HostListener('window:beforeunload', ['$event'])
  unloadNotification(): boolean {
    return this.opsogForm.pristine;
  }
}

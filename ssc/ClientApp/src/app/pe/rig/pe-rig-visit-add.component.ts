import { Component, Input, HostListener, ViewChild, OnInit } from '@angular/core';
import { FormBuilder, FormGroup } from '@angular/forms';
import { MatPaginator, MatSort } from '@angular/material';
import { MatStepper } from '@angular/material/stepper';
import { Router } from '@angular/router';
import { Observable } from 'rxjs';
import { HttpClient, HttpEventType } from '@angular/common/http';

import { PeRigVisit } from './pe-rig-visit';
import { SnackbarService, SnackbarApi } from '../../snackbar.service';
import { DialogService } from '../../dialog.service';
import { TitleService } from '../../navigation/title/title.service';

@Component({
	selector: 'app-pe-rig-visit-add',
	templateUrl: './pe-rig-visit-add.component.html',
	styleUrls: ['./pe-rig-visit.scss']
})
export class PeRigVisitAddComponent implements OnInit {
	@Input() locations: Location[];
	loading = false;
	suspendedForm: FormGroup;

	isUploading = false;
	isLoading = false;
	isSaving = false;
	modified_count = 0;
	created_count = 0;
	progressPercent: number;
	fileName: string;

	@ViewChild('fileInput', { static: true }) fileInput;
	@ViewChild('stepper', { static: true }) private stepper: MatStepper;
	@ViewChild(MatPaginator, { static: true }) paginator: MatPaginator;
	@ViewChild(MatSort, { static: true }) sort: MatSort;

	tmp_id: string;
	data_mode = 'all';
	resultsLength = 0;

	data: PeRigVisit[] = [];
	data_error_count = 0;
	displayedColumns: string[] = [
		'info', 'well', 'install_date', 'off_date', 'lifting', 'type', 'downhole', 'IsRodRotator',
		'pumping_size', 'cap', 'off_days', 'lifetime', 'fig_curr_gross', 'fig_curr_net',
		'wc', 'pump_eff', 'intake', 'subm', 'remarks',
		'sr_tigaperempat', 'sr_tujuhperlapan', 'sr_satu',
		'pprl', 'mprl', 'mprl_per_prl', 'pip', 'calc_pd',
		'fillage', 'spm', 'sl', 'at_tiga', 'at_tujuh', 'at_satu'
	];
	headerColumns1: string[] = [
		'info', 'well', 'rig_installation', 'pump', 'sr', 'prl', 'operating', 'remarks'
	];
	headerColumns2: string[] = [
		'install_date', 'off_date', 'lifting', 'type', 'downhole', 'IsRodRotator',
		'pumping_size', 'cap', 'off_days', 'lifetime', 'fig_curr_gross', 'fig_curr_net',
		'wc', 'pump_eff', 'intake', 'subm',
		'sr_tigaperempat', 'sr_tujuhperlapan', 'sr_satu',
		'pprl', 'mprl', 'mprl_per_prl', 'pip', 'calc_pd',
		'fillage', 'spm', 'sl', 'at_tiga', 'at_tujuh', 'at_satu'
	];

	constructor(
		private formBuilder: FormBuilder,
		private router: Router,
		private snackbarService: SnackbarService,
		private dialogService: DialogService,
		private titleService: TitleService,
		private http: HttpClient
	) { }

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

		this.suspendedForm = this.formBuilder.group({});
		this.paginator.page.subscribe(() => this.loadData());
	}

	listRigVisit() {
		this.router.navigate(['pe', 'rig', 'list']);
	}

	canDeactivate(): Observable<boolean> | boolean {
		if (this.suspendedForm.pristine) {
			return true;
		}
		return this.dialogService.confirm('Discard changes?');
	}

	handleFile(event) {
		this.progressPercent = null;
		this.fileName = event.target.files[0].name;
		const reader = new FileReader();
		reader.onload = (e: any) => { };
		reader.readAsDataURL(event.target.files[0]);
	}

	onUpload() {
		const fd = new FormData();
		this.isUploading = true;
		fd.append('files', this.fileInput.nativeElement.files[0]);
		this.http.post('/api/pe/RigVisit/UploadFiles', fd, {
			reportProgress: true,
			observe: 'events'
		})
		.subscribe(event => {
			if (event.type === HttpEventType.UploadProgress) {
				const total = event.total ? event.total : event.loaded;
				this.progressPercent = Math.round((event.loaded / total) * 100);
			} else if (event.type === HttpEventType.Response) {
				this.isUploading = false;
				this.data_error_count = event.body['error_count'];
				this.tmp_id = event.body['_id'];
				this.stepper.selected.completed = true;
				this.stepper.next();
				this.loadData();
				if (this.data_error_count > 0) {
					this.snackbarService.status.next(new SnackbarApi(true, 'There are ' + this.data_error_count + ' error(s) in your data.', 'dismiss'));
				}
			}
		});
	}

	loadData() {
		if (!this.tmp_id) return;

		this.isLoading = true;
		const httpOption = {
			params: {
				_id: this.tmp_id,
				page: this.paginator.pageIndex.toString(),
				pageSize: this.paginator.pageSize.toString(),
				mode: this.data_mode
			}
		};

		this.http.get<any>('/api/pe/RigVisit/Tmp', httpOption).subscribe(res => {
			this.isLoading = false;
			this.data = res['items'];
			this.data_error_count = res['error_count'];
			this.resultsLength = res['total_count'];
		}, error => {
			this.isLoading = false;
			this.snackbarService.status.next(new SnackbarApi(true, error['message'], 'dismiss'));
		});
	}

	saveData() {
		this.isSaving = true;
		this.http.get<any>('/api/pe/RigVisit/SaveData', { params: { _id: this.tmp_id } }).subscribe(res => {
			this.isSaving = false;
			this.modified_count = res['modified_count'];
			this.created_count = res['created_count'];
			this.stepper.selected.completed = true;
			this.stepper.next();
			this.snackbarService.status.next(new SnackbarApi(true, res['total_count'] + ' item(s) saved successfully.', 'dismiss'));
		}, error => {
			this.isSaving = false;
			this.snackbarService.status.next(new SnackbarApi(true, error['message'], 'dismiss'));
		});
	}

	resetData() {
		this.isUploading = false;
		this.isLoading = false;
		this.isSaving = false;
		this.modified_count = 0;
		this.created_count = 0;
		this.progressPercent = 0;
		this.fileName = '';
		this.data = [];
		this.data_error_count = 0;
		this.resultsLength = 0;
		this.tmp_id = null;
		this.data_mode = 'all';
		this.snackbarService.status.next(new SnackbarApi(false));
	}

	@HostListener('window:beforeunload', ['$event'])
	unloadNotification($event: any) {
		return this.suspendedForm.pristine;
	}
}

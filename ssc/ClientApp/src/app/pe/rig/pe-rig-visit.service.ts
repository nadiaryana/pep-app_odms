import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { BehaviorSubject, Observable } from 'rxjs';
import { map } from 'rxjs/operators';
import { Router, RouterStateSnapshot, ActivatedRoute } from '@angular/router';

import { PeRigVisit } from './pe-rig-visit';

@Injectable({
  providedIn: 'root'
})

export class PeRigVisitService {
  
  constructor(
	private http: HttpClient,
  ) { 
	
  }

    add(_pe_rigvisit: Partial<PeRigVisit>[]) {
		return this.http.post<any>('/api/pe/RigVisit', _pe_rigvisit)
		.pipe(map(res => {
			return res;
		}));
    }

	getWells() {
		return this.http.get<{ items: string[]; }>('/api/pe/RigVisit/Wells');
	}

	getDaily(well: string) {
		return this.http.get<{ well?: string; date?: string; lifting?: string; type?: string; }>('/api/pe/RigVisit/Daily', {
			params: { well }
		});
	}

	getLastOffDate(well: string, excludeId?: string) {
		const params: { well: string; exclude_id?: string } = { well };
		if (excludeId) params.exclude_id = excludeId;
		return this.http.get<{ well?: string; off_date?: string; }>('/api/pe/RigVisit/LastOffDate', {
			params: params
		});
	}
	
	deletePeRigVisit(_pe_rigvisit: PeRigVisit) {
		return this.http.post<any>('/api/pe/RigVisit/Delete', _pe_rigvisit)
		.pipe(map(res => {
			return res;
		}));
	}
	
	editPeRigVisit(_pe_rigvisit: PeRigVisit) {
		return this.http.post<any>('/api/pe/RigVisit/Edit', _pe_rigvisit)
		.pipe(map(res => {
			return res;
		}));
	}
	
	getOne(_pe_rigvisit: PeRigVisit): Observable<PeRigVisit> {
		return this.http.post<any>('/api/pe/RigVisit', _pe_rigvisit)
			.pipe(map(res => res));
	}
	updateRigVisit(id: string, payload: Partial<PeRigVisit>) {
		// Encode ID to handle special characters like #
		const encodedId = encodeURIComponent(id);
		return this.http.patch(`/api/pe/RigVisit/${encodedId}`, payload);
	}
}

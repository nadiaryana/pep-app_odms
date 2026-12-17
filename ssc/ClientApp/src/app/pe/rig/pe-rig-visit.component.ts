import { Component } from '@angular/core';
import { MatSnackBar } from '@angular/material';

@Component({
  selector: 'app-pe-rig-visit',
  templateUrl: './pe-rig-visit.component.html',
  styleUrls: ['./pe-rig-visit.scss']
})
export class PeRigVisitComponent { 
  constructor (
  public snackBar: MatSnackBar
  ) {}
}
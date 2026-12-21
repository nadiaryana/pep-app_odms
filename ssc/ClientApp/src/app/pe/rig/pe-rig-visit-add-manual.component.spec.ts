import { async, ComponentFixture, TestBed } from '@angular/core/testing';

import { PeRigVisitAddComponent} from './pe-rig-visit-add-manual.component';

describe('PeRigVisitAddComponent', () => {
  let component: PeRigVisitAddComponent;
  let fixture: ComponentFixture<PeRigVisitAddComponent>;

  beforeEach(async(() => {
    TestBed.configureTestingModule({
      declarations: [ PeRigVisitAddComponent ]
    })
    .compileComponents();
  }));

  beforeEach(() => {
    fixture = TestBed.createComponent(PeRigVisitAddComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});

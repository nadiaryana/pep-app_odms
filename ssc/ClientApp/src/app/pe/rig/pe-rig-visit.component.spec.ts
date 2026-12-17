import { async, ComponentFixture, TestBed } from '@angular/core/testing';
import { PeRigVisitComponent } from './pe-rig-visit.component';

describe('PeRigVisitComponent', () => {
  let component: PeRigVisitComponent;
  let fixture: ComponentFixture<PeRigVisitComponent>;

  beforeEach(async(() => {
    TestBed.configureTestingModule({
      declarations: [ PeRigVisitComponent ]
    })
    .compileComponents();
  }));

  beforeEach(() => {
    fixture = TestBed.createComponent(PeRigVisitComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});

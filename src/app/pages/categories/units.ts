import { Component } from '@angular/core';
import { DanhBaComponent } from '../danh-ba';

@Component({
  selector: 'app-units',
  imports: [DanhBaComponent],
  template: '<app-danh-ba loai="units" />',
})
export class DonViTinhComponent {}

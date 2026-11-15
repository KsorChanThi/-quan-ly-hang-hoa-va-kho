import { Component } from '@angular/core';
import { RouterOutlet } from '@angular/router';

@Component({
  selector: 'app-auth',
  standalone: true,
  imports: [RouterOutlet], // Bắt buộc phải import RouterOutlet để nhúng trang con vào
  templateUrl: './auth.html'
})
export class AuthComponent {}
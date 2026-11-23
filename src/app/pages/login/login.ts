import { Component } from '@angular/core';
import { FormBuilder, FormGroup, Validators, ReactiveFormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { CommonModule } from '@angular/common';
import { HttpClient } from '@angular/common/http'; // Import thêm HttpClient

@Component({
  selector: 'app-login',
  standalone: true,
  imports: [ReactiveFormsModule, CommonModule],
  templateUrl: './login.html'
})
export class LoginComponent {
  loginForm: FormGroup;
  errorMessage: string | undefined;
  isLoading: boolean = false; // Trạng thái loading để khóa nút bấm khi đang gọi API

  constructor(
    private fb: FormBuilder, 
    private router: Router,
    private http: HttpClient // Tiêm HttpClient
  ) {
    this.loginForm = this.fb.group({
      username: ['', Validators.required],
      password: ['', [Validators.required, Validators.minLength(6)]]
    });
  }

  onSubmit() {
    if (this.loginForm.invalid) {
      return; // Dừng lại nếu form chưa hợp lệ
    }

    this.isLoading = true;
    this.errorMessage = undefined;
    const loginData = this.loginForm.value;

    // Gọi API thật sang Controller Auth của .NET
    this.http.post<any>('http://localhost:5000/api/auth/login', loginData).subscribe({
      next: (res) => {
        // Nếu Backend .NET tạo ra JWT, lưu nó vào LocalStorage để dùng cho các request sau
        if (res.token) {
          localStorage.setItem('jwt_token', res.token);
        }
        
        this.isLoading = false;
        this.router.navigate(['/admin/dashboard']); // Chuyển trang khi thành công
      },
      error: (err) => {
        this.isLoading = false;
        console.error('Lỗi đăng nhập:', err);
        
        // Bắt chính xác lỗi HTTP 401 Unauthorized từ .NET trả về
        if (err.status === 401) {
          this.errorMessage = 'Sai tên đăng nhập hoặc mật khẩu!';
        } else {
          this.errorMessage = 'Lỗi kết nối đến máy chủ!';
        }
      }
    });
  }
}
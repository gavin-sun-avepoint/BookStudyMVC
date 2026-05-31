(function () {
    const storageKey = "booksystem.auth";
    const flashKey = "booksystem.flash";
    const body = document.body;
    const pageKey = body?.dataset.page ?? "";

    document.addEventListener("DOMContentLoaded", initialize);

    function initialize() {
        applyAuthState();
        bindLogout();
        showFlashMessage();

        if (pageKey === "home") {
            initializeHome();
            return;
        }

        if (pageKey === "admin") {
            initializeAdmin();
            return;
        }

        if (pageKey === "student") {
            initializeStudent();
        }
    }

    function initializeHome() {
        const loginForm = document.getElementById("login-form");
        const loginStatus = document.getElementById("login-status");
        const roleSelect = loginForm?.elements.namedItem("role");
        const accountInput = loginForm?.elements.namedItem("account");
        const passwordInput = loginForm?.elements.namedItem("password");
        const auth = readAuth();

        if (auth?.token && auth?.role) {
            setStatus(loginStatus, "检测到本地已保存登录状态，点击下方快捷入口可直接进入工作台。", "info");
        }

        roleSelect?.addEventListener("change", () => {
            if (!(accountInput instanceof HTMLInputElement) || !(passwordInput instanceof HTMLInputElement) || !(roleSelect instanceof HTMLSelectElement)) {
                return;
            }

            if (roleSelect.value === "Admin") {
                accountInput.placeholder = "例如：admin";
                passwordInput.placeholder = "例如：Admin123!";
            } else {
                accountInput.placeholder = "例如：S1001";
                passwordInput.placeholder = "例如：Student123!";
            }
        });

        loginForm?.addEventListener("submit", async (event) => {
            event.preventDefault();
            if (!(loginForm instanceof HTMLFormElement)) {
                return;
            }

            const formData = new FormData(loginForm);
            const payload = {
                account: String(formData.get("account") ?? "").trim(),
                password: String(formData.get("password") ?? "").trim(),
                role: String(formData.get("role") ?? "").trim()
            };

            if (!payload.account || !payload.password || !payload.role) {
                setStatus(loginStatus, "请完整填写账号、密码和身份。", "error");
                return;
            }

            try {
                setSubmitting(loginForm, true);
                setStatus(loginStatus, "正在登录...", "info");
                const response = await apiRequest("/api/auth/login", {
                    method: "POST",
                    body: payload,
                    requireAuth: false
                });

                writeAuth(response);
                writeFlash(`欢迎回来，${response.displayName}。`);
                window.location.href = response.role === "Admin" ? "/Dashboard/Admin" : "/Dashboard/Student";
            } catch (error) {
                setStatus(loginStatus, getErrorMessage(error, "登录失败，请检查账号和密码。"), "error");
            } finally {
                setSubmitting(loginForm, false);
            }
        });
    }

    async function initializeAdmin() {
        const auth = requireRole("Admin");
        if (!auth) {
            return;
        }

        const adminName = document.getElementById("admin-name");
        const adminStatus = document.getElementById("admin-status");
        const studentStatus = document.getElementById("student-status");
        const bookStatus = document.getElementById("book-status");
        const borrowStatus = document.getElementById("borrow-status");
        const studentForm = document.getElementById("student-form");
        const addBookForm = document.getElementById("add-book-form");
        const borrowForm = document.getElementById("borrow-form");
        const studentsBody = document.getElementById("students-table-body");
        const booksBody = document.getElementById("books-table-body");
        const borrowBody = document.getElementById("borrow-table-body");
        const dashboardState = {
            students: [],
            books: [],
            borrowRecords: []
        };

        if (adminName) {
            adminName.textContent = auth.displayName ?? "管理员";
        }

        const dueInput = borrowForm?.elements.namedItem("dueAt");
        if (dueInput instanceof HTMLInputElement && !dueInput.value) {
            dueInput.value = toDateTimeLocal(addDays(new Date(), 14));
        }

        studentForm?.addEventListener("submit", async (event) => {
            event.preventDefault();
            if (!(studentForm instanceof HTMLFormElement)) {
                return;
            }

            const formData = new FormData(studentForm);
            const studentId = String(formData.get("studentId") ?? "").trim();
            const payload = {
                studentNumber: String(formData.get("studentNumber") ?? "").trim(),
                fullName: String(formData.get("fullName") ?? "").trim(),
                email: emptyToNull(formData.get("email")),
                phone: emptyToNull(formData.get("phone")),
                department: emptyToNull(formData.get("department")),
                password: String(formData.get("password") ?? "")
            };

            if (!payload.studentNumber || !payload.fullName) {
                setStatus(studentStatus, "学号和姓名不能为空。", "error");
                return;
            }

            if (!studentId && !payload.password.trim()) {
                setStatus(studentStatus, "新建学生时必须填写初始密码。", "error");
                return;
            }

            try {
                setSubmitting(studentForm, true);
                const method = studentId ? "PUT" : "POST";
                const path = studentId ? `/api/admin/students/${studentId}` : "/api/admin/students";
                await apiRequest(path, { method, body: payload });
                setStatus(studentStatus, studentId ? "学生信息已更新。" : "学生已创建。", "success");
                resetStudentForm(studentForm);
                await refreshAdminDashboard(dashboardState, { studentsBody, booksBody, borrowBody, adminStatus, borrowForm });
            } catch (error) {
                setStatus(studentStatus, getErrorMessage(error, "保存学生失败。"), "error");
            } finally {
                setSubmitting(studentForm, false);
            }
        });

        addBookForm?.addEventListener("submit", async (event) => {
            event.preventDefault();
            if (!(addBookForm instanceof HTMLFormElement)) {
                return;
            }

            const formData = new FormData(addBookForm);
            const payload = {
                title: String(formData.get("title") ?? "").trim(),
                author: String(formData.get("author") ?? "").trim(),
                isbn: String(formData.get("isbn") ?? "").trim(),
                category: emptyToNull(formData.get("category")),
                publisher: emptyToNull(formData.get("publisher")),
                stock: Number(formData.get("stock") ?? 0),
                publishedOn: emptyToNull(formData.get("publishedOn"))
            };

            if (!payload.title || !payload.author || !payload.isbn || !payload.stock) {
                setStatus(bookStatus, "请填写完整的图书基础信息。", "error");
                return;
            }

            try {
                setSubmitting(addBookForm, true);
                await apiRequest("/api/admin/books", { method: "POST", body: payload });
                addBookForm.reset();
                setStatus(bookStatus, "图书已添加。", "success");
                await refreshAdminDashboard(dashboardState, { studentsBody, booksBody, borrowBody, adminStatus, borrowForm });
            } catch (error) {
                setStatus(bookStatus, getErrorMessage(error, "添加图书失败。"), "error");
            } finally {
                setSubmitting(addBookForm, false);
            }
        });

        borrowForm?.addEventListener("submit", async (event) => {
            event.preventDefault();
            if (!(borrowForm instanceof HTMLFormElement)) {
                return;
            }

            const formData = new FormData(borrowForm);
            const payload = {
                studentId: Number(formData.get("studentId") ?? 0),
                bookId: Number(formData.get("bookId") ?? 0),
                dueAt: String(formData.get("dueAt") ?? ""),
                notes: emptyToNull(formData.get("notes"))
            };

            if (!payload.studentId || !payload.bookId || !payload.dueAt) {
                setStatus(borrowStatus, "请选择学生、图书并填写应还时间。", "error");
                return;
            }

            try {
                setSubmitting(borrowForm, true);
                await apiRequest("/api/admin/borrow-records", { method: "POST", body: payload });
                borrowForm.reset();
                const nextDue = borrowForm.elements.namedItem("dueAt");
                if (nextDue instanceof HTMLInputElement) {
                    nextDue.value = toDateTimeLocal(addDays(new Date(), 14));
                }
                setStatus(borrowStatus, "借阅记录已登记。", "success");
                await refreshAdminDashboard(dashboardState, { studentsBody, booksBody, borrowBody, adminStatus, borrowForm });
            } catch (error) {
                setStatus(borrowStatus, getErrorMessage(error, "登记借阅失败。"), "error");
            } finally {
                setSubmitting(borrowForm, false);
            }
        });

        studentsBody?.addEventListener("click", (event) => {
            const button = event.target instanceof HTMLElement ? event.target.closest("button[data-edit-student]") : null;
            if (!button || !(studentForm instanceof HTMLFormElement)) {
                return;
            }

            const studentId = Number(button.getAttribute("data-edit-student"));
            const student = dashboardState.students.find((item) => item.id === studentId);
            if (!student) {
                return;
            }

            fillStudentForm(studentForm, student);
            setStatus(studentStatus, `正在编辑学生：${student.fullName}`, "info");
            studentForm.scrollIntoView({ behavior: "smooth", block: "start" });
        });

        borrowBody?.addEventListener("click", async (event) => {
            const button = event.target instanceof HTMLElement ? event.target.closest("button[data-return-record]") : null;
            if (!button) {
                return;
            }

            const recordId = Number(button.getAttribute("data-return-record"));
            if (!recordId) {
                return;
            }

            try {
                button.setAttribute("disabled", "disabled");
                await apiRequest(`/api/admin/borrow-records/${recordId}/return`, { method: "POST" });
                setStatus(borrowStatus, "已完成归还登记。", "success");
                await refreshAdminDashboard(dashboardState, { studentsBody, booksBody, borrowBody, adminStatus, borrowForm });
            } catch (error) {
                button.removeAttribute("disabled");
                setStatus(borrowStatus, getErrorMessage(error, "归还登记失败。"), "error");
            }
        });

        await refreshAdminDashboard(dashboardState, { studentsBody, booksBody, borrowBody, adminStatus, borrowForm });
    }

    async function initializeStudent() {
        const auth = requireRole("Student");
        if (!auth) {
            return;
        }

        const studentName = document.getElementById("student-name");
        const profileForm = document.getElementById("profile-form");
        const profileStatus = document.getElementById("profile-status");
        const recordsBody = document.getElementById("student-records-body");
        const booksBody = document.getElementById("student-books-body");

        if (studentName) {
            studentName.textContent = auth.displayName ?? "同学";
        }

        profileForm?.addEventListener("submit", async (event) => {
            event.preventDefault();
            if (!(profileForm instanceof HTMLFormElement)) {
                return;
            }

            const formData = new FormData(profileForm);
            const payload = {
                fullName: String(formData.get("fullName") ?? "").trim(),
                email: emptyToNull(formData.get("email")),
                phone: emptyToNull(formData.get("phone")),
                department: emptyToNull(formData.get("department"))
            };

            if (!payload.fullName) {
                setStatus(profileStatus, "姓名不能为空。", "error");
                return;
            }

            try {
                setSubmitting(profileForm, true);
                const profile = await apiRequest("/api/student/profile", {
                    method: "PUT",
                    body: payload
                });
                fillProfileForm(profileForm, profile);
                updateAuthDisplayName(profile.fullName);
                if (studentName) {
                    studentName.textContent = profile.fullName;
                }
                setStatus(profileStatus, "个人资料已更新。", "success");
            } catch (error) {
                setStatus(profileStatus, getErrorMessage(error, "更新个人资料失败。"), "error");
            } finally {
                setSubmitting(profileForm, false);
            }
        });

        try {
            const [profile, records, books] = await Promise.all([
                apiRequest("/api/student/profile"),
                apiRequest("/api/student/borrow-records"),
                apiRequest("/api/student/books")
            ]);

            if (profileForm instanceof HTMLFormElement) {
                fillProfileForm(profileForm, profile);
            }

            if (studentName) {
                studentName.textContent = profile.fullName;
            }

            renderTable(recordsBody, records, (record) => `
                <tr>
                    <td>${escapeHtml(record.bookTitle)}</td>
                    <td>${formatDateTime(record.borrowedAt)}</td>
                    <td>${formatDateTime(record.dueAt)}</td>
                    <td>${record.returnedAt ? formatDateTime(record.returnedAt) : "未归还"}</td>
                    <td>${escapeHtml(record.notes ?? "-")}</td>
                </tr>
            `, 5, "暂无借阅记录");

            renderTable(booksBody, books, (book) => `
                <tr>
                    <td>${escapeHtml(book.title)}</td>
                    <td>${escapeHtml(book.author)}</td>
                    <td>${escapeHtml(book.category ?? "-")}</td>
                    <td>${escapeHtml(String(book.availableCount))}</td>
                </tr>
            `, 4, "暂无馆藏信息");
        } catch (error) {
            setStatus(profileStatus, getErrorMessage(error, "加载学生数据失败。"), "error");
        }
    }

    async function refreshAdminDashboard(state, elements) {
        const [overview, students, books, borrowRecords] = await Promise.all([
            apiRequest("/api/admin/overview"),
            apiRequest("/api/admin/students"),
            apiRequest("/api/admin/books"),
            apiRequest("/api/admin/borrow-records")
        ]);

        state.students = students;
        state.books = books;
        state.borrowRecords = borrowRecords;

        setMetric("total-students", overview.totalStudents);
        setMetric("total-books", overview.totalBooks);
        setMetric("available-books", overview.availableBooks);
        setMetric("active-records", overview.activeBorrowRecords);

        renderTable(elements.studentsBody, students, (student) => `
            <tr>
                <td>${escapeHtml(student.studentNumber)}</td>
                <td>${escapeHtml(student.fullName)}</td>
                <td>${escapeHtml(student.department ?? "-")}</td>
                <td>${escapeHtml(student.email ?? "-")}</td>
                <td>${escapeHtml(student.phone ?? "-")}</td>
                <td>
                    <div class="row-actions">
                        <button class="button button--ghost button--small" type="button" data-edit-student="${student.id}">编辑</button>
                    </div>
                </td>
            </tr>
        `, 6, "暂无学生数据");

        renderTable(elements.booksBody, books, (book) => `
            <tr>
                <td>${escapeHtml(book.title)}</td>
                <td>${escapeHtml(book.author)}</td>
                <td>${escapeHtml(book.isbn)}</td>
                <td>${escapeHtml(book.category ?? "-")}</td>
                <td>${escapeHtml(`${book.availableCount} / ${book.stock}`)}</td>
                <td>${escapeHtml(book.createdBy ?? "系统")}</td>
            </tr>
        `, 6, "暂无图书数据");

        renderTable(elements.borrowBody, borrowRecords, (record) => {
            const action = record.returnedAt
                ? "<span>已归还</span>"
                : `<button class="button button--small button--secondary" type="button" data-return-record="${record.id}">办理归还</button>`;

            return `
                <tr>
                    <td>${escapeHtml(record.studentName)}<br /><small>${escapeHtml(record.studentNumber)}</small></td>
                    <td>${escapeHtml(record.bookTitle)}</td>
                    <td>${formatDateTime(record.borrowedAt)}</td>
                    <td>${formatDateTime(record.dueAt)}</td>
                    <td>${record.returnedAt ? "已归还" : "借出中"}</td>
                    <td>${action}</td>
                </tr>
            `;
        }, 6, "暂无借阅记录");

        populateSelect(elements.borrowForm?.elements.namedItem("studentId"), students, (student) => ({
            value: student.id,
            label: `${student.fullName} (${student.studentNumber})`
        }), "请选择学生");

        populateSelect(elements.borrowForm?.elements.namedItem("bookId"), books.filter((book) => book.availableCount > 0), (book) => ({
            value: book.id,
            label: `${book.title} (${book.availableCount}/${book.stock})`
        }), "请选择图书");

        setStatus(elements.adminStatus, "数据已同步到最新状态。", "success");
    }

    function setMetric(id, value) {
        const element = document.getElementById(id);
        if (element) {
            element.textContent = String(value ?? 0);
        }
    }

    function renderTable(target, items, renderRow, columnCount, emptyText) {
        if (!target) {
            return;
        }

        if (!Array.isArray(items) || items.length === 0) {
            target.innerHTML = `<tr><td colspan="${columnCount}" class="table-empty">${escapeHtml(emptyText)}</td></tr>`;
            return;
        }

        target.innerHTML = items.map((item) => renderRow(item)).join("");
    }

    function fillStudentForm(form, student) {
        setFormValue(form, "studentId", student.id);
        setFormValue(form, "studentNumber", student.studentNumber);
        setFormValue(form, "fullName", student.fullName);
        setFormValue(form, "email", student.email ?? "");
        setFormValue(form, "phone", student.phone ?? "");
        setFormValue(form, "department", student.department ?? "");
        setFormValue(form, "password", "");
    }

    function resetStudentForm(form) {
        form.reset();
        setFormValue(form, "studentId", "");
    }

    function fillProfileForm(form, profile) {
        setFormValue(form, "fullName", profile.fullName);
        setFormValue(form, "studentNumber", profile.studentNumber);
        setFormValue(form, "email", profile.email ?? "");
        setFormValue(form, "phone", profile.phone ?? "");
        setFormValue(form, "department", profile.department ?? "");
    }

    function setFormValue(form, name, value) {
        const field = form.elements.namedItem(name);
        if (field instanceof HTMLInputElement || field instanceof HTMLTextAreaElement || field instanceof HTMLSelectElement) {
            field.value = value == null ? "" : String(value);
        }
    }

    function populateSelect(field, items, projector, placeholder) {
        if (!(field instanceof HTMLSelectElement)) {
            return;
        }

        const options = [`<option value="">${escapeHtml(placeholder)}</option>`].concat(
            items.map((item) => {
                const option = projector(item);
                return `<option value="${escapeHtml(String(option.value))}">${escapeHtml(option.label)}</option>`;
            })
        );

        field.innerHTML = options.join("");
    }

    function bindLogout() {
        const logoutButton = document.querySelector('[data-action="logout"]');
        logoutButton?.addEventListener("click", async () => {
            try {
                await apiRequest("/api/auth/logout", { method: "POST" });
            } catch (error) {
            }

            clearAuth();
            writeFlash("已退出登录。");
            window.location.href = "/";
        });
    }

    function requireRole(expectedRole) {
        const auth = readAuth();
        if (!auth?.token || !auth?.role) {
            clearAuth();
            writeFlash("请先登录后再访问该页面。");
            window.location.href = "/";
            return null;
        }

        if (isExpired(auth.expiresAt)) {
            clearAuth();
            writeFlash("登录状态已过期，请重新登录。");
            window.location.href = "/";
            return null;
        }

        if (auth.role !== expectedRole) {
            writeFlash("当前身份与页面不匹配，已跳转到对应工作台。");
            window.location.href = auth.role === "Admin" ? "/Dashboard/Admin" : "/Dashboard/Student";
            return null;
        }

        return auth;
    }

    function applyAuthState() {
        const auth = readAuth();
        const isAuthenticated = !!(auth?.token && !isExpired(auth.expiresAt));

        if (!isAuthenticated && auth?.token) {
            clearAuth();
        }

        body.classList.toggle("is-authenticated", isAuthenticated);
    }

    function showFlashMessage() {
        const flash = window.sessionStorage.getItem(flashKey);
        if (!flash) {
            return;
        }

        window.sessionStorage.removeItem(flashKey);
        const loginStatus = document.getElementById("login-status");
        const adminStatus = document.getElementById("admin-status");
        const profileStatus = document.getElementById("profile-status");
        const target = loginStatus || adminStatus || profileStatus;
        if (target) {
            setStatus(target, flash, "info");
        }
    }

    function writeFlash(message) {
        window.sessionStorage.setItem(flashKey, message);
    }

    function writeAuth(response) {
        const auth = {
            token: response.token,
            role: response.role,
            displayName: response.displayName,
            expiresAt: response.expiresAt,
            userId: response.userId
        };

        window.localStorage.setItem(storageKey, JSON.stringify(auth));
        applyAuthState();
    }

    function readAuth() {
        try {
            const raw = window.localStorage.getItem(storageKey);
            return raw ? JSON.parse(raw) : null;
        } catch (error) {
            clearAuth();
            return null;
        }
    }

    function updateAuthDisplayName(displayName) {
        const auth = readAuth();
        if (!auth) {
            return;
        }

        auth.displayName = displayName;
        window.localStorage.setItem(storageKey, JSON.stringify(auth));
    }

    function clearAuth() {
        window.localStorage.removeItem(storageKey);
        applyAuthState();
    }

    async function apiRequest(url, options) {
        const settings = options ?? {};
        const headers = new Headers(settings.headers ?? {});
        const auth = readAuth();

        if (settings.body !== undefined) {
            headers.set("Content-Type", "application/json");
        }

        if (settings.requireAuth !== false && auth?.token) {
            headers.set("Authorization", `Bearer ${auth.token}`);
        }

        const response = await window.fetch(url, {
            method: settings.method ?? "GET",
            headers,
            body: settings.body !== undefined ? JSON.stringify(settings.body) : undefined
        });

        if (response.status === 401) {
            clearAuth();
            writeFlash("登录状态无效，请重新登录。");
            if (pageKey !== "home") {
                window.location.href = "/";
            }
            throw new Error("未授权");
        }

        if (response.status === 204) {
            return null;
        }

        const payload = await tryReadJson(response);
        if (!response.ok) {
            throw new Error(payload?.message || payload?.title || response.statusText || "请求失败");
        }

        return payload;
    }

    async function tryReadJson(response) {
        const contentType = response.headers.get("content-type") ?? "";
        if (!contentType.includes("application/json")) {
            return null;
        }

        return response.json();
    }

    function setSubmitting(form, isSubmitting) {
        if (!(form instanceof HTMLFormElement)) {
            return;
        }

        const controls = form.querySelectorAll("button, input, select, textarea");
        controls.forEach((control) => {
            if (isSubmitting) {
                control.setAttribute("disabled", "disabled");
            } else {
                control.removeAttribute("disabled");
            }
        });
    }

    function setStatus(element, message, tone) {
        if (!element) {
            return;
        }

        element.textContent = message ?? "";
        if (tone) {
            element.dataset.tone = tone;
        } else {
            delete element.dataset.tone;
        }
    }

    function emptyToNull(value) {
        const text = String(value ?? "").trim();
        return text ? text : null;
    }

    function getErrorMessage(error, fallback) {
        return error instanceof Error && error.message ? error.message : fallback;
    }

    function formatDateTime(value) {
        if (!value) {
            return "-";
        }

        const date = new Date(value);
        if (Number.isNaN(date.getTime())) {
            return String(value);
        }

        return new Intl.DateTimeFormat("zh-CN", {
            year: "numeric",
            month: "2-digit",
            day: "2-digit",
            hour: "2-digit",
            minute: "2-digit"
        }).format(date);
    }

    function toDateTimeLocal(date) {
        const year = date.getFullYear();
        const month = String(date.getMonth() + 1).padStart(2, "0");
        const day = String(date.getDate()).padStart(2, "0");
        const hours = String(date.getHours()).padStart(2, "0");
        const minutes = String(date.getMinutes()).padStart(2, "0");
        return `${year}-${month}-${day}T${hours}:${minutes}`;
    }

    function addDays(date, days) {
        const next = new Date(date);
        next.setDate(next.getDate() + days);
        return next;
    }

    function isExpired(value) {
        if (!value) {
            return true;
        }

        const expiresAt = new Date(value);
        if (Number.isNaN(expiresAt.getTime())) {
            return false;
        }

        return expiresAt.getTime() <= Date.now();
    }

    function escapeHtml(value) {
        return String(value ?? "")
            .replaceAll("&", "&amp;")
            .replaceAll("<", "&lt;")
            .replaceAll(">", "&gt;")
            .replaceAll('"', "&quot;")
            .replaceAll("'", "&#39;");
    }
})();
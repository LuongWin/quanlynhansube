import os

impl_plan_path = r"C:\Users\ASUS\.gemini\antigravity-ide\brain\0ba2150d-bbfa-4d6d-851b-92a5300f0aeb\implementation_plan.md"
db_schema_path = r"C:\Users\ASUS\.gemini\antigravity-ide\brain\0ba2150d-bbfa-4d6d-851b-92a5300f0aeb\database_schema_plan.md"
md_out_path = r"C:\Users\ASUS\source\repos\QuanLyNhanSuHRM\TaiLieu-Doc\md\TaiLieuHeThong.md"
html_out_path = r"C:\Users\ASUS\source\repos\QuanLyNhanSuHRM\TaiLieu-Doc\doc\TaiLieuHeThong.html"

with open(impl_plan_path, 'r', encoding='utf-8') as f:
    impl_content = f.read()

with open(db_schema_path, 'r', encoding='utf-8') as f:
    db_content = f.read()

flow_diagrams = """
---

## 4. Sơ Đồ Luồng Nghiệp Vụ (Flow Diagrams)

### 4.1. Sơ đồ luồng Chấm Công (Attendance Flow)

```mermaid
sequenceDiagram
    actor NV as Nhân Viên
    participant UI as HRM Client (Angular)
    participant API as HRM API
    participant DB as SQL Server
    
    NV->>UI: Bấm nút "Chấm Công"
    UI->>API: POST /api/cham-cong/check-in
    API->>API: Kiểm tra IP hợp lệ (so với IP Whitelist)
    alt IP không hợp lệ
        API-->>UI: 403 Forbidden (Sai IP)
        UI-->>NV: Báo lỗi "Vui lòng dùng mạng công ty"
    else IP hợp lệ
        API->>DB: Truy vấn dữ liệu chấm công hôm nay
        alt Đã chấm công vào
            API->>DB: Cập nhật GioRa = Now
        else Chưa chấm công vào
            API->>DB: Tạo bản ghi mới (GioVao = Now)
        end
        DB-->>API: Lưu thành công
        API-->>UI: 200 OK
        UI-->>NV: Hiển thị thông báo thành công
    end
```

### 4.2. Sơ đồ luồng Xin Nghỉ Phép & Phê Duyệt

```mermaid
sequenceDiagram
    actor NV as Nhân Viên
    actor QL as Quản Lý
    participant UI as HRM Client (Angular)
    participant API as HRM API
    participant DB as SQL Server
    participant RMQ as RabbitMQ
    participant Worker as Background Worker
    
    NV->>UI: Điền form Xin nghỉ phép
    UI->>API: POST /api/don-tu
    API->>DB: Lưu DonTu (TrangThai = ChoXetDuyet)
    API->>RMQ: Publish Event (CoDonTuMoi)
    API-->>UI: 200 OK
    RMQ->>Worker: Consume Event
    Worker->>Worker: Gửi Email thông báo cho Quản lý
    
    QL->>UI: Xem danh sách chờ duyệt
    QL->>UI: Bấm "Duyệt đơn"
    UI->>API: POST /api/don-tu/{id}/duyet
    API->>DB: Cập nhật TrangThai = DaDuyet
    API->>RMQ: Publish Event (DonTuDaDuyet)
    API-->>UI: 200 OK
    RMQ->>Worker: Consume Event
    Worker->>Worker: Gửi Email phản hồi cho Nhân viên
```

### 4.3. Sơ đồ luồng Giao Việc (Kanban Task Flow)

```mermaid
sequenceDiagram
    actor NV1 as Người Giao (QL)
    actor NV2 as Người Nhận
    participant API as HRM API
    participant DB as SQL Server
    participant SignalR as SignalR Hub
    
    NV1->>API: POST /api/giao-viec (Tạo Task)
    API->>DB: Lưu GiaoViec (TrangThai = ChuaLam)
    API->>DB: Lưu ThongBao
    API->>SignalR: Push Notification tới Người Nhận
    SignalR-->>NV2: Hiển thị Toast "Có task mới"
    API-->>NV1: 200 OK
    
    NV2->>API: PUT /api/giao-viec/{id}/trang-thai (Kéo thả Kanban)
    API->>DB: Cập nhật TrangThai = DangLam/HoanThanh
    API->>SignalR: Push Notification tới Người Giao
    SignalR-->>NV1: Toast "Task đã được cập nhật"
    API-->>NV2: 200 OK
```
"""

full_md = impl_content + "\n\n" + db_content + "\n\n" + flow_diagrams

with open(md_out_path, 'w', encoding='utf-8') as f:
    f.write(full_md)

html_template = """<!DOCTYPE html>
<html lang="vi" data-theme="dark">
<head>
    <meta charset="UTF-8">
    <meta name="viewport" content="width=device-width, initial-scale=1.0">
    <title>Tài Liệu Hệ Thống HRM</title>
    <!-- Marked.js for Markdown parsing -->
    <script src="https://cdn.jsdelivr.net/npm/marked/marked.min.js"></script>
    <!-- Mermaid.js for Diagrams -->
    <script src="https://cdn.jsdelivr.net/npm/mermaid/dist/mermaid.min.js"></script>
    <!-- Highlight.js for Code Syntax -->
    <link rel="stylesheet" href="https://cdnjs.cloudflare.com/ajax/libs/highlight.js/11.9.0/styles/github-dark.min.css" id="hljs-style">
    <script src="https://cdnjs.cloudflare.com/ajax/libs/highlight.js/11.9.0/highlight.min.js"></script>
    <style>
        :root[data-theme="dark"] {
            --bg-color: #0d1117;
            --text-color: #c9d1d9;
            --link-color: #58a6ff;
            --border-color: #30363d;
            --sidebar-bg: #161b22;
            --sidebar-width: 300px;
            --accent-color: #238636;
            --active-bg: #1f6feb33;
            --active-border: #58a6ff;
            --mermaid-bg: #fff;
            --pre-bg: #161b22;
        }
        :root[data-theme="light"] {
            --bg-color: #ffffff;
            --text-color: #24292f;
            --link-color: #0969da;
            --border-color: #d0d7de;
            --sidebar-bg: #f6f8fa;
            --sidebar-width: 300px;
            --accent-color: #2da44e;
            --active-bg: #d0d7de;
            --active-border: #0969da;
            --mermaid-bg: #fff;
            --pre-bg: #f6f8fa;
        }
        
        body {
            font-family: -apple-system, BlinkMacSystemFont, "Segoe UI", Roboto, Helvetica, Arial, sans-serif;
            background-color: var(--bg-color);
            color: var(--text-color);
            margin: 0;
            display: flex;
            line-height: 1.6;
            transition: background-color 0.3s, color 0.3s;
        }
        
        /* Sidebar Styles */
        #sidebar {
            width: var(--sidebar-width);
            background-color: var(--sidebar-bg);
            border-right: 1px solid var(--border-color);
            height: 100vh;
            overflow-y: auto;
            position: fixed;
            padding: 20px;
            box-sizing: border-box;
            transition: transform 0.3s ease, background-color 0.3s;
            z-index: 1000;
        }
        #sidebar.collapsed {
            transform: translateX(-100%);
        }
        #sidebar-header {
            display: flex;
            justify-content: space-between;
            align-items: center;
            margin-bottom: 20px;
        }
        #sidebar h3 { 
            color: var(--text-color); 
            margin: 0; 
        }
        #sidebar ul { list-style: none; padding-left: 0; }
        #sidebar ul li { margin-bottom: 8px; }
        #sidebar a {
            color: var(--text-color);
            text-decoration: none;
            font-size: 14px;
            display: block;
            padding: 6px 10px;
            border-radius: 4px;
            border-left: 3px solid transparent;
            transition: background-color 0.2s, color 0.2s;
        }
        #sidebar a:hover { 
            background-color: var(--border-color); 
        }
        #sidebar a.active {
            background-color: var(--active-bg);
            border-left: 3px solid var(--active-border);
            font-weight: 600;
        }
        .submenu { padding-left: 15px !important; font-size: 13px; }
        
        /* Content Styles */
        #content-wrapper {
            margin-left: var(--sidebar-width);
            width: 100%;
            transition: margin-left 0.3s ease;
        }
        #content-wrapper.expanded {
            margin-left: 0;
        }
        
        /* Controls Toolbar */
        #controls {
            position: sticky;
            top: 0;
            background-color: var(--bg-color);
            border-bottom: 1px solid var(--border-color);
            padding: 10px 40px;
            display: flex;
            gap: 10px;
            z-index: 100;
            transition: background-color 0.3s;
        }
        
        button {
            background-color: var(--sidebar-bg);
            color: var(--text-color);
            border: 1px solid var(--border-color);
            padding: 5px 12px;
            border-radius: 6px;
            cursor: pointer;
            font-size: 14px;
            font-weight: 500;
            transition: background-color 0.2s;
        }
        button:hover {
            background-color: var(--border-color);
        }
        
        #content {
            padding: 20px 40px 100px 40px;
            max-width: 900px;
            box-sizing: border-box;
        }
        
        h1, h2, h3, h4 { color: var(--text-color); border-bottom: 1px solid var(--border-color); padding-bottom: 8px; margin-top: 1.5em; scroll-margin-top: 60px; }
        a { color: var(--link-color); text-decoration: none; }
        a:hover { text-decoration: underline; }
        code { background-color: rgba(110,118,129,0.4); padding: 0.2em 0.4em; border-radius: 6px; font-family: monospace; font-size: 85%; }
        pre { background-color: var(--pre-bg); padding: 16px; border-radius: 6px; overflow: auto; border: 1px solid var(--border-color); }
        pre code { background-color: transparent; padding: 0; }
        table { border-collapse: collapse; width: 100%; margin: 16px 0; }
        th, td { border: 1px solid var(--border-color); padding: 8px 13px; }
        th { background-color: var(--sidebar-bg); }
        blockquote { border-left: 4px solid var(--border-color); color: #8b949e; margin: 0; padding: 0 1em; }
        .mermaid { background-color: var(--mermaid-bg); padding: 10px; border-radius: 6px; margin: 16px 0; color: #000; overflow-x: auto; text-align: center; }
    </style>
</head>
<body>
    <div id="sidebar">
        <div id="sidebar-header">
            <h3>Mục Lục</h3>
        </div>
        <ul id="toc"></ul>
    </div>
    
    <div id="content-wrapper">
        <div id="controls">
            <button id="toggle-sidebar" title="Thu gọn / Mở rộng Mục lục">☰ Thu gọn</button>
            <button id="toggle-theme" title="Chuyển chế độ Sáng / Tối">☀️ Giao diện Sáng</button>
        </div>
        <div id="content"></div>
    </div>
    
    <script type="text/markdown" id="markdown-source">
__MARKDOWN_CONTENT__
    </script>
    
    <script>
        // 1. Khởi tạo Giao diện (Sáng/Tối)
        const htmlEl = document.documentElement;
        const themeBtn = document.getElementById('toggle-theme');
        const hljsStyle = document.getElementById('hljs-style');
        
        const savedTheme = localStorage.getItem('hrm-theme') || 'dark';
        setTheme(savedTheme);
        
        themeBtn.addEventListener('click', () => {
            const currentTheme = htmlEl.getAttribute('data-theme');
            const newTheme = currentTheme === 'dark' ? 'light' : 'dark';
            setTheme(newTheme);
        });
        
        function setTheme(theme) {
            htmlEl.setAttribute('data-theme', theme);
            localStorage.setItem('hrm-theme', theme);
            themeBtn.innerHTML = theme === 'dark' ? '☀️ Giao diện Sáng' : '🌓 Giao diện Tối';
            
            // Đổi CSS highlight.js cho phù hợp
            if(theme === 'dark') {
                hljsStyle.href = 'https://cdnjs.cloudflare.com/ajax/libs/highlight.js/11.9.0/styles/github-dark.min.css';
            } else {
                hljsStyle.href = 'https://cdnjs.cloudflare.com/ajax/libs/highlight.js/11.9.0/styles/github.min.css';
            }
        }
        
        // 2. Nút Thu gọn Sidebar
        const sidebar = document.getElementById('sidebar');
        const contentWrapper = document.getElementById('content-wrapper');
        const toggleSidebarBtn = document.getElementById('toggle-sidebar');
        
        const savedSidebarState = localStorage.getItem('hrm-sidebar') || 'expanded';
        if(savedSidebarState === 'collapsed') {
            toggleSidebarState();
        }
        
        toggleSidebarBtn.addEventListener('click', () => {
            toggleSidebarState();
            const isCollapsed = sidebar.classList.contains('collapsed');
            localStorage.setItem('hrm-sidebar', isCollapsed ? 'collapsed' : 'expanded');
        });
        
        function toggleSidebarState() {
            sidebar.classList.toggle('collapsed');
            contentWrapper.classList.toggle('expanded');
            if(sidebar.classList.contains('collapsed')) {
                toggleSidebarBtn.innerHTML = '☰ Hiện Mục lục';
            } else {
                toggleSidebarBtn.innerHTML = '☰ Thu gọn';
            }
        }
        
        // 3. Render Markdown & Mermaid
        const markdownContent = document.getElementById('markdown-source').textContent;
        mermaid.initialize({ startOnLoad: false, theme: 'default' });
        
        const renderer = new marked.Renderer();
        const originalCodeRenderer = renderer.code.bind(renderer);
        renderer.code = function(code, language, isEscaped) {
            if (language === 'mermaid') {
                return '<div class="mermaid">' + code + '</div>';
            }
            return originalCodeRenderer(code, language, isEscaped);
        };
        marked.setOptions({ renderer: renderer });
        
        document.getElementById('content').innerHTML = marked.parse(markdownContent);
        hljs.highlightAll();
        
        setTimeout(() => {
            try { mermaid.run(); } catch(e) { console.error('Mermaid render error', e); }
        }, 100);
        
        // 4. Tạo Mục Lục (TOC) & Xử lý Highlight (Intersection Observer)
        const headers = document.querySelectorAll('#content h2, #content h3');
        const toc = document.getElementById('toc');
        const tocLinks = [];
        
        headers.forEach(header => {
            if (!header.id) {
                header.id = header.innerText.toLowerCase().replace(/[^a-z0-9A-Z_]+/g, '-');
            }
            const li = document.createElement('li');
            const a = document.createElement('a');
            a.href = '#' + header.id;
            a.innerText = header.innerText;
            a.setAttribute('data-target', header.id);
            
            if (header.tagName === 'H3') {
                li.classList.add('submenu');
            }
            li.appendChild(a);
            toc.appendChild(li);
            tocLinks.push(a);
        });
        
        // Highlight logic khi scroll
        const observerOptions = {
            root: null,
            rootMargin: '-60px 0px -80% 0px', // Header offset
            threshold: 0
        };
        
        const observer = new IntersectionObserver((entries) => {
            entries.forEach(entry => {
                if(entry.isIntersecting) {
                    // Xoá active cũ
                    tocLinks.forEach(link => link.classList.remove('active'));
                    // Set active mới
                    const activeLink = document.querySelector(`a[data-target="${entry.target.id}"]`);
                    if(activeLink) {
                        activeLink.classList.add('active');
                        // Tự động cuộn TOC tới mục đang active
                        activeLink.scrollIntoView({ behavior: 'smooth', block: 'nearest' });
                    }
                }
            });
        }, observerOptions);
        
        headers.forEach(header => observer.observe(header));
        
        // Cập nhật active khi click menu
        toc.addEventListener('click', (e) => {
            if(e.target.tagName === 'A') {
                tocLinks.forEach(link => link.classList.remove('active'));
                e.target.classList.add('active');
            }
        });
        
        // 5. Ghi nhớ & Khôi phục Tọa độ cuộn (Scroll Position)
        const savedScroll = sessionStorage.getItem('hrm-scroll-y');
        if(savedScroll) {
            setTimeout(() => {
                window.scrollTo({ top: parseInt(savedScroll, 10), behavior: 'instant' });
            }, 150); // Đợi mermaid và DOM render xong
        }
        
        window.addEventListener('scroll', () => {
            sessionStorage.setItem('hrm-scroll-y', window.scrollY);
        });
        
    </script>
</body>
</html>"""

full_html = html_template.replace("__MARKDOWN_CONTENT__", full_md.replace("</script>", "<\\/script>"))

with open(html_out_path, 'w', encoding='utf-8') as f:
    f.write(full_html)

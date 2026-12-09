import os

def update_html(md_path, html_path):
    with open(md_path, 'r', encoding='utf-8') as f:
        md_content = f.read()

    with open(html_path, 'r', encoding='utf-8') as f:
        html_content = f.read()

    start_tag = '<script type="text/markdown" id="markdown-source">\n'
    end_tag = '\n    </script>'

    start_idx = html_content.find(start_tag)
    end_idx = html_content.find(end_tag, start_idx)

    if start_idx != -1 and end_idx != -1:
        new_html = html_content[:start_idx + len(start_tag)] + md_content + html_content[end_idx:]
        with open(html_path, 'w', encoding='utf-8') as f:
            f.write(new_html)
        print(f"Updated {html_path}")
    else:
        print(f"Tags not found in {html_path}")

update_html('TaiLieu-Doc/md/TaiLieuHeThong.md', 'TaiLieu-Doc/doc/TaiLieuHeThong.html')
update_html('TaiLieu-Doc/md/SoDoVaLuongCode.md', 'TaiLieu-Doc/doc/SoDoVaLuongCode.html')

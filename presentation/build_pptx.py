"""Generate TrustBank project defense PowerPoint."""
from pptx import Presentation
from pptx.util import Inches, Pt, Emu
from pptx.dml.color import RGBColor
from pptx.enum.text import PP_ALIGN, MSO_ANCHOR
from pptx.enum.shapes import MSO_SHAPE
from pptx.oxml.ns import nsmap
from pptx.oxml import parse_xml
from copy import deepcopy

NAVY = RGBColor(0x0B, 0x1F, 0x33)
NAVY2 = RGBColor(0x12, 0x30, 0x4A)
TEAL = RGBColor(0x2F, 0x9E, 0x8F)
GOLD = RGBColor(0xF0, 0xB4, 0x29)
WHITE = RGBColor(0xFF, 0xFF, 0xFF)
MUTED = RGBColor(0xD0, 0xDC, 0xE8)
LIGHT = RGBColor(0xE8, 0xF0, 0xF7)

prs = Presentation()
prs.slide_width = Inches(13.333)
prs.slide_height = Inches(7.5)


def set_run(run, size=18, bold=False, color=WHITE, font="Calibri"):
    run.font.name = font
    run.font.size = Pt(size)
    run.font.bold = bold
    run.font.color.rgb = color


def add_bg(slide, color=NAVY):
    shape = slide.shapes.add_shape(
        MSO_SHAPE.RECTANGLE, 0, 0, prs.slide_width, prs.slide_height
    )
    shape.fill.solid()
    shape.fill.fore_color.rgb = color
    shape.line.fill.background()
    # send to back
    spTree = slide.shapes._spTree
    sp = shape._element
    spTree.remove(sp)
    spTree.insert(2, sp)
    return shape


def add_accent_bar(slide):
    bar = slide.shapes.add_shape(
        MSO_SHAPE.RECTANGLE, 0, 0, Inches(0.18), prs.slide_height
    )
    bar.fill.solid()
    bar.fill.fore_color.rgb = TEAL
    bar.line.fill.background()


def add_footer(slide, page, total=20):
    box = slide.shapes.add_textbox(Inches(0.5), Inches(7.05), Inches(10), Inches(0.35))
    tf = box.text_frame
    p = tf.paragraphs[0]
    run = p.add_run()
    run.text = f"TrustBank Management System — Project Defense    |    {page} / {total}"
    set_run(run, 11, False, MUTED)

    box2 = slide.shapes.add_textbox(Inches(10.5), Inches(7.05), Inches(2.5), Inches(0.35))
    tf2 = box2.text_frame
    p2 = tf2.paragraphs[0]
    p2.alignment = PP_ALIGN.RIGHT
    run2 = p2.add_run()
    run2.text = "v1.3.1 · SQLite"
    set_run(run2, 11, False, TEAL)


def title_slide(lines_title, subtitle_lines, meta_line):
    slide = prs.slides.add_slide(prs.slide_layouts[6])  # blank
    add_bg(slide, NAVY)
    # teal strip
    strip = slide.shapes.add_shape(
        MSO_SHAPE.RECTANGLE, 0, Inches(5.9), prs.slide_width, Inches(1.6)
    )
    strip.fill.solid()
    strip.fill.fore_color.rgb = NAVY2
    strip.line.fill.background()

    eye = slide.shapes.add_textbox(Inches(0.9), Inches(1.6), Inches(11), Inches(0.4))
    r = eye.text_frame.paragraphs[0].add_run()
    r.text = "PROJECT DEFENSE PRESENTATION"
    set_run(r, 14, True, TEAL)

    title = slide.shapes.add_textbox(Inches(0.9), Inches(2.1), Inches(11.5), Inches(1.8))
    tf = title.text_frame
    tf.word_wrap = True
    for i, line in enumerate(lines_title):
        p = tf.paragraphs[0] if i == 0 else tf.add_paragraph()
        run = p.add_run()
        run.text = line
        set_run(run, 40, True, WHITE)

    sub = slide.shapes.add_textbox(Inches(0.9), Inches(4.1), Inches(11), Inches(1.2))
    tf = sub.text_frame
    tf.word_wrap = True
    for i, line in enumerate(subtitle_lines):
        p = tf.paragraphs[0] if i == 0 else tf.add_paragraph()
        run = p.add_run()
        run.text = line
        set_run(run, 18, False, MUTED)

    meta = slide.shapes.add_textbox(Inches(0.9), Inches(6.25), Inches(11.5), Inches(0.8))
    r = meta.text_frame.paragraphs[0].add_run()
    r.text = meta_line
    set_run(r, 14, False, GOLD)
    return slide


def content_slide(title, bullets=None, twocol=None, table=None, lead=None, page=1):
    slide = prs.slides.add_slide(prs.slide_layouts[6])
    add_bg(slide, NAVY)
    add_accent_bar(slide)

    t = slide.shapes.add_textbox(Inches(0.55), Inches(0.35), Inches(12), Inches(0.7))
    r = t.text_frame.paragraphs[0].add_run()
    r.text = title
    set_run(r, 28, True, WHITE)

    # underline
    line = slide.shapes.add_shape(
        MSO_SHAPE.RECTANGLE, Inches(0.55), Inches(1.05), Inches(2.2), Inches(0.06)
    )
    line.fill.solid()
    line.fill.fore_color.rgb = TEAL
    line.line.fill.background()

    y = 1.3
    if lead:
        box = slide.shapes.add_textbox(Inches(0.55), Inches(y), Inches(12), Inches(0.7))
        tf = box.text_frame
        tf.word_wrap = True
        r = tf.paragraphs[0].add_run()
        r.text = lead
        set_run(r, 16, False, MUTED)
        y = 2.0

    if bullets:
        box = slide.shapes.add_textbox(Inches(0.55), Inches(y), Inches(12), Inches(4.6))
        tf = box.text_frame
        tf.word_wrap = True
        for i, item in enumerate(bullets):
            p = tf.paragraphs[0] if i == 0 else tf.add_paragraph()
            p.level = 0
            p.space_after = Pt(8)
            run = p.add_run()
            run.text = "•  " + item
            set_run(run, 18, False, LIGHT)

    if twocol:
        left, right = twocol
        for col_i, (heading, items) in enumerate((left, right)):
            x = 0.55 if col_i == 0 else 6.9
            card = slide.shapes.add_shape(
                MSO_SHAPE.ROUNDED_RECTANGLE,
                Inches(x),
                Inches(y),
                Inches(5.8),
                Inches(4.5),
            )
            card.fill.solid()
            card.fill.fore_color.rgb = NAVY2
            card.line.color.rgb = RGBColor(0x2A, 0x4A, 0x66)

            h = slide.shapes.add_textbox(Inches(x + 0.3), Inches(y + 0.25), Inches(5.2), Inches(0.45))
            r = h.text_frame.paragraphs[0].add_run()
            r.text = heading
            set_run(r, 18, True, GOLD)

            b = slide.shapes.add_textbox(Inches(x + 0.3), Inches(y + 0.85), Inches(5.2), Inches(3.4))
            tf = b.text_frame
            tf.word_wrap = True
            for i, item in enumerate(items):
                p = tf.paragraphs[0] if i == 0 else tf.add_paragraph()
                p.space_after = Pt(6)
                run = p.add_run()
                run.text = "•  " + item
                set_run(run, 15, False, LIGHT)

    if table:
        headers, rows = table
        cols = len(headers)
        rows_n = len(rows) + 1
        width = Inches(12.2)
        height = Inches(min(0.55 * rows_n, 5.0))
        shape = slide.shapes.add_table(rows_n, cols, Inches(0.55), Inches(y), width, height)
        tbl = shape.table
        for c, htext in enumerate(headers):
            cell = tbl.cell(0, c)
            cell.text = htext
            for p in cell.text_frame.paragraphs:
                for run in p.runs:
                    set_run(run, 14, True, NAVY)
            cell.fill.solid()
            cell.fill.fore_color.rgb = TEAL
        for r_i, row in enumerate(rows):
            for c, val in enumerate(row):
                cell = tbl.cell(r_i + 1, c)
                cell.text = val
                for p in cell.text_frame.paragraphs:
                    for run in p.runs:
                        set_run(run, 13, False, WHITE if (r_i % 2 == 0) else LIGHT)
                cell.fill.solid()
                cell.fill.fore_color.rgb = NAVY2 if r_i % 2 == 0 else RGBColor(0x0F, 0x28, 0x3E)

    add_footer(slide, page)
    return slide


def threecol_slide(title, cols, page=1, lead=None):
    slide = prs.slides.add_slide(prs.slide_layouts[6])
    add_bg(slide, NAVY)
    add_accent_bar(slide)

    t = slide.shapes.add_textbox(Inches(0.55), Inches(0.35), Inches(12), Inches(0.7))
    r = t.text_frame.paragraphs[0].add_run()
    r.text = title
    set_run(r, 28, True, WHITE)

    line = slide.shapes.add_shape(
        MSO_SHAPE.RECTANGLE, Inches(0.55), Inches(1.05), Inches(2.2), Inches(0.06)
    )
    line.fill.solid()
    line.fill.fore_color.rgb = TEAL
    line.line.fill.background()

    y = 1.25
    if lead:
        box = slide.shapes.add_textbox(Inches(0.55), Inches(y), Inches(12), Inches(0.55))
        tf = box.text_frame
        tf.word_wrap = True
        r = tf.paragraphs[0].add_run()
        r.text = lead
        set_run(r, 15, False, MUTED)
        y = 1.85

    w = 3.85
    gap = 0.25
    for i, (heading, items) in enumerate(cols):
        x = 0.55 + i * (w + gap)
        card = slide.shapes.add_shape(
            MSO_SHAPE.ROUNDED_RECTANGLE, Inches(x), Inches(y), Inches(w), Inches(4.6)
        )
        card.fill.solid()
        card.fill.fore_color.rgb = NAVY2
        card.line.color.rgb = RGBColor(0x2A, 0x4A, 0x66)

        h = slide.shapes.add_textbox(Inches(x + 0.22), Inches(y + 0.22), Inches(w - 0.4), Inches(0.5))
        r = h.text_frame.paragraphs[0].add_run()
        r.text = heading
        set_run(r, 16, True, GOLD)

        b = slide.shapes.add_textbox(Inches(x + 0.22), Inches(y + 0.85), Inches(w - 0.4), Inches(3.5))
        tf = b.text_frame
        tf.word_wrap = True
        for j, item in enumerate(items):
            p = tf.paragraphs[0] if j == 0 else tf.add_paragraph()
            p.space_after = Pt(5)
            run = p.add_run()
            run.text = "•  " + item
            set_run(run, 13, False, LIGHT)

    add_footer(slide, page)
    return slide


# ---- Slides ----
title_slide(
    ["TrustBank", "Management System"],
    [
        "A secure Windows desktop banking application for administrators,",
        "employees, and clients — with portable SQLite storage and one-click install.",
    ],
    "Version 1.3.1   ·   C# WinForms · .NET 4.8.1   ·   SQLite   ·   2026",
)

content_slide(
    "Agenda",
    bullets=[
        "01  Introduction & Problem",
        "02  Objectives & Scope",
        "03  Methodology",
        "04  System Architecture & Technology Stack",
        "05  Database Design (SQLite)",
        "06  Features by Role (Admin / Employee / Client)",
        "07  Security Design",
        "08  Advanced Modules (Ledger, Approvals, Backup)",
        "09  Deployment, Demo & Challenges",
        "10  Conclusion & Q&A",
    ],
    page=2,
)

content_slide(
    "Introduction",
    lead="Banks and small financial offices need reliable digital operations without complex server setup on every PC.",
    twocol=(
        (
            "The Problem",
            [
                "Manual / spreadsheet banking is error-prone",
                "SQL Server / LocalDB installs fail on new PCs",
                "Staff need different access levels",
                "Security, audit, and reporting often missing",
            ],
        ),
        (
            "Our Solution",
            [
                "Desktop app with 3 role-based dashboards",
                "Built-in SQLite database (no SQL Server)",
                "Installer + website for any Windows PC",
                "Security, ledger, approvals, backup, auto-update",
            ],
        ),
    ),
    page=3,
)

content_slide(
    "Project Objectives",
    twocol=(
        (
            "Primary Goals",
            [
                "Digitize core banking operations",
                "Support Admin, Employee, and Client workflows",
                "Enforce authentication, authorization, and audit",
                "Make installation simple on any new PC",
            ],
        ),
        (
            "Success Criteria",
            [
                "Download → Install → Sign in works with no DB setup",
                "Role-based UI with permission control",
                "Secure password storage (PBKDF2)",
                "Public download site with installer & updates",
            ],
        ),
    ),
    page=4,
)

content_slide(
    "Scope",
    twocol=(
        (
            "In Scope",
            [
                "Role-based login (Admin / Employee / Client)",
                "Accounts, deposits, withdrawals, transfers",
                "Loans, reports, audit logs",
                "Permissions, lockout, session timeout",
                "Ledger + large-amount approvals",
                "Backup/restore & auto-update",
                "Windows installer + Netlify website",
            ],
        ),
        (
            "Out of Scope",
            [
                "Real online banking / internet payments",
                "Mobile apps (iOS / Android)",
                "Multi-branch cloud hosting (local SQLite release)",
                "ATM / card terminal hardware integration",
                "Regulatory core-banking certification",
            ],
        ),
    ),
    page=5,
)

threecol_slide(
    "Methodology",
    [
        ("1–2 Analysis & Design", [
            "Identify banking roles and operations",
            "Define security requirements",
            "Design permission matrix",
            "Plan data model & UI flows",
        ]),
        ("3–4 Build & Harden", [
            "Implement WinForms modules",
            "DataAccess + SQLite schema",
            "PBKDF2, lockout, session guard",
            "Approvals and audit logging",
        ]),
        ("5–6 Package & Deliver", [
            "Inno Setup installer",
            "Portable ZIP package",
            "Publish to Netlify",
            "Verify fresh-PC install path",
        ]),
    ],
    page=6,
    lead="Iterative development with continuous packaging and deployment.",
)

content_slide(
    "System Architecture",
    table=(
        ["Layer", "Components", "Responsibility"],
        [
            ["Presentation", "LoginForm, Form1/2/3", "Role-based UI dashboards"],
            ["Application", "Session, Permissions, Theme", "Auth state & access control"],
            ["Data Access", "DataAccess, SqlDialect, Config", "Queries, schema, business ops"],
            ["Storage", "SQLite TrustBank.db", "%LocalAppData%\\TrustBank"],
            ["Distribution", "Setup.exe + Netlify", "Install, download, auto-update"],
        ],
    ),
    page=7,
)

content_slide(
    "Technology Stack",
    table=(
        ["Layer", "Technology", "Why"],
        [
            ["Language", "C# · .NET Framework 4.8.1", "Stable Windows desktop platform"],
            ["UI", "Windows Forms", "Native office-PC experience"],
            ["Database", "SQLite (Microsoft.Data.Sqlite)", "Zero-server, portable file DB"],
            ["Security", "PBKDF2-SHA256, lockout, sessions", "Protect credentials & idle sessions"],
            ["Installer", "Inno Setup", "Professional Windows Setup.exe"],
            ["Hosting", "Netlify", "Public download + update JSON"],
            ["Testing", "xUnit", "Schema / connection verification"],
        ],
    ),
    page=8,
)

content_slide(
    "Database Design (SQLite)",
    lead="Single local file: %LOCALAPPDATA%\\TrustBank\\TrustBank.db — created automatically on first launch.",
    twocol=(
        (
            "Core Tables",
            [
                "Users — credentials, role, lockout",
                "UserPermissions — feature flags",
                "Accounts — balances & status",
                "Transactions — deposit/withdraw/transfer",
                "Loans — loan lifecycle",
                "LoginHistory / AuditLogs",
            ],
        ),
        (
            "Phase 2 + Benefits",
            [
                "LedgerEntries — double-entry posting",
                "ApprovalRequests — large amounts",
                "No SQL Server required",
                "No LocalDB required",
                "No database.config for demo install",
                "Works on any new Windows PC",
            ],
        ),
    ),
    page=9,
)

threecol_slide(
    "User Roles Overview",
    [
        ("Administrator", [
            "Full system control",
            "Users & permissions",
            "Finance overview",
            "Loans & reports",
            "Approvals & audit",
            "Backup / restore",
        ]),
        ("Employee", [
            "Day-to-day banking desk",
            "Open accounts",
            "Deposit / withdraw / transfer",
            "Customer search",
            "Individual reports",
            "Permission-gated actions",
        ]),
        ("Client", [
            "Self-service portal",
            "View accounts & balances",
            "Allowed cash operations",
            "Transaction history",
            "Profile & password",
            "Clear role-focused UI",
        ]),
    ],
    page=10,
    lead="Permissions are stored in the database and enforced in navigation and actions.",
)

content_slide(
    "Administrator Features",
    bullets=[
        "Dashboard and system health overview",
        "Finance overview and transaction monitoring",
        "All users management with role assignment",
        "Per-user permission matrix (Finance, Loans, Deposits, Withdrawals, Transfers, Reports, User Management)",
        "Accounts, loans, cards, and notifications views",
        "Reports and large-amount approval queue",
        "Audit logs and login history",
        "Database backup & restore from Settings",
        "Security settings and auto-update awareness",
    ],
    page=11,
)

content_slide(
    "Employee & Client Features",
    twocol=(
        (
            "Employee Desk",
            [
                "Register new customers",
                "Open Savings / Current accounts",
                "Deposit, withdraw, transfer",
                "Search accounts and history",
                "Individual customer report",
                "Change password",
                "Limited by assigned permissions",
            ],
        ),
        (
            "Client Portal",
            [
                "Personal dashboard and balances",
                "My accounts",
                "Deposit / withdraw / transfer (allowed)",
                "Transaction history",
                "Profile management",
                "Change password",
                "Simple self-service experience",
            ],
        ),
    ),
    page=12,
)

content_slide(
    "Security Design",
    twocol=(
        (
            "Authentication",
            [
                "Role-aware login (Admin / Employee / Client)",
                "PBKDF2-SHA256 password hashing (salted, 100k iterations)",
                "Automatic upgrade of old plaintext hashes",
                "Password policy: min 8 chars, letter + digit",
            ],
        ),
        (
            "Protection Controls",
            [
                "Lockout after 5 failed attempts (15 minutes)",
                "Idle session timeout (20 minutes)",
                "Account disable support",
                "Login history + audit logging",
                "Last-admin protection",
            ],
        ),
    ),
    page=13,
)

threecol_slide(
    "Advanced Modules (Phase 2)",
    [
        ("Double-Entry Ledger", [
            "Balanced debit/credit posts",
            "Tied to cash movements",
            "Stronger financial integrity",
            "LedgerEntries table",
        ]),
        ("Approvals", [
            "Threshold: amounts ≥ $5,000",
            "Pending approval requests",
            "Admin review workflow",
            "Approve or reject",
        ]),
        ("Backup & Reports", [
            "One-click SQLite backup",
            "Restore from .bak file",
            "Account statements",
            "Summary report export",
        ]),
    ],
    page=14,
)

content_slide(
    "Deployment Model",
    twocol=(
        (
            "For End Users",
            [
                "Open https://trusstbank.netlify.app",
                "Download TrustBank_Setup.exe",
                "Install and open TrustBank",
                "Sign in with a demo account",
                "DB file created automatically",
                "No SQL Server / LocalDB needed",
            ],
        ),
        (
            "For Maintainers",
            [
                "package-release.ps1 builds Release + Setup",
                "Inno Setup compiles the installer",
                "Netlify hosts website + downloads",
                "updates/latest.json powers auto-update",
                "Current release: v1.3.1 (SQLite)",
            ],
        ),
    ),
    page=15,
)

content_slide(
    "Live Demo Plan",
    twocol=(
        (
            "Demo Accounts",
            [
                "Admin: admin / admin123",
                "Employee: employee / employee123",
                "Client: client / client123",
                "Login footer must show: v1.3.1 · SQLite",
            ],
        ),
        (
            "What to Show",
            [
                "Fresh launch / DB creation",
                "Three role dashboards",
                "Deposit / transfer flow",
                "Permission difference",
                "Approvals / audit (optional)",
                "Website download page",
            ],
        ),
    ),
    page=16,
)

content_slide(
    "Challenges & Solutions",
    table=(
        ["Challenge", "Solution"],
        [
            ["SQL LocalDB login failed on new PCs", "Migrated fully to portable SQLite"],
            ["Complex first-time setup", "One Setup.exe + auto schema/seed"],
            ["Weak password storage risk", "PBKDF2 hashing + policy + lockout"],
            ["Role confusion / over-access", "Separate forms + DB permission flags"],
            ["Keeping users on latest build", "Netlify update feed + in-app checker"],
        ],
    ),
    page=17,
)

content_slide(
    "Future Enhancements",
    twocol=(
        (
            "Near Term",
            [
                "Multi-language UI",
                "Richer charts and analytics",
                "Email / SMS notifications",
                "Stronger password-reset workflow",
            ],
        ),
        (
            "Longer Term",
            [
                "Optional cloud / multi-user server mode",
                "Web or mobile companion app",
                "Branch / multi-tenant support",
                "Deeper compliance reporting",
            ],
        ),
    ),
    page=18,
)

content_slide(
    "Conclusion",
    lead="TrustBank delivers a complete, role-based bank management desktop system that any Windows PC can install and use — securely — without SQL Server complexity.",
    bullets=[
        "Three user roles with clear workflows",
        "SQLite portability — install and run on any PC",
        "Security controls: hashing, lockout, sessions, audit",
        "Ledger, approvals, backup, and reporting",
        "Professional installer and public website (v1.3.1)",
    ],
    page=19,
)

# Thank you / Q&A
slide = prs.slides.add_slide(prs.slide_layouts[6])
add_bg(slide, NAVY)
strip = slide.shapes.add_shape(
    MSO_SHAPE.RECTANGLE, 0, Inches(5.9), prs.slide_width, Inches(1.6)
)
strip.fill.solid()
strip.fill.fore_color.rgb = NAVY2
strip.line.fill.background()

eye = slide.shapes.add_textbox(Inches(0.9), Inches(2.2), Inches(11), Inches(0.4))
r = eye.text_frame.paragraphs[0].add_run()
r.text = "THANK YOU"
set_run(r, 14, True, TEAL)

title = slide.shapes.add_textbox(Inches(0.9), Inches(2.7), Inches(11.5), Inches(1.2))
r = title.text_frame.paragraphs[0].add_run()
r.text = "Questions & Discussion"
set_run(r, 40, True, WHITE)

sub = slide.shapes.add_textbox(Inches(0.9), Inches(4.1), Inches(11), Inches(1.0))
tf = sub.text_frame
tf.word_wrap = True
p = tf.paragraphs[0]
r = p.add_run()
r.text = "TrustBank Management System · Version 1.3.1"
set_run(r, 18, False, MUTED)
p2 = tf.add_paragraph()
r2 = p2.add_run()
r2.text = "https://trusstbank.netlify.app/"
set_run(r2, 18, False, GOLD)

meta = slide.shapes.add_textbox(Inches(0.9), Inches(6.3), Inches(11.5), Inches(0.6))
r = meta.text_frame.paragraphs[0].add_run()
r.text = "Demo: admin / admin123   ·   employee / employee123   ·   client / client123"
set_run(r, 14, False, LIGHT)

out_paths = [
    r"c:\Users\Finance\OneDrive\Desktop\Bank_Managemenrt_System\presentation\TrustBank_Defense.pptx",
    r"c:\Users\Finance\OneDrive\Desktop\TrustBank_Defense.pptx",
]
for path in out_paths:
    prs.save(path)
    print("Saved:", path)

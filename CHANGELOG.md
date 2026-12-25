# Changelog

## 1.7.1 (2026-12-25) — 창 크기와 업데이트 고침 · Window size and update fixes
- GripOn 창을 최소화하거나 최대화했다가 되돌릴 때마다 높이가 늘어나던 문제를 고쳤습니다
- 앱 안에서 업데이트하면 지금 쓰는 GripOn 이 그 자리에서 바뀝니다. 모든 사용자용으로 폴더를 직접 골라 설치했을 때 사용자 폴더에 하나 더 깔리고 쓰던 것은 옛 버전으로 남던 문제를 고쳤습니다

---
- The GripOn window no longer gains height each time it comes back from minimised or maximised
- Updating from inside the app now replaces the GripOn you use. If it was installed for all users in a folder of your choice, a second copy went into your user folder and the one in use stayed old

## 1.7.0 (2026-12-25) — 새 이름 GripOn (옛 이름 ControlNow) · New name: GripOn (formerly ControlNow)
- **이름이 GripOn 으로 바뀌었습니다** (옛 이름 ControlNow). 설정과 기록은 그대로 이어집니다. 업데이트하면 바로 가기 이름도 함께 바뀝니다. 명령줄 이름은 `gripon` 이고, `controlnow` 도 계속 됩니다
- 새 아이콘과 새 시작 애니메이션, 새 포인트 색
- **업데이트한 뒤 다시 켜기** (설정 › 업데이트): 끄면 새 버전으로 바꾸기만 하고 앱을 다시 열지 않습니다
- **명령줄**: `gripon status --json` 은 켜져 있는지 · 쉬는 중인지 · 연결된 컨트롤러 · 지금 프로필을 알려 주고, `gripon pause` · `gripon resume` 으로 켜져 있는 앱을 멈추고 다시 하게 할 수 있습니다. `profiles` · `bindings` 도 `--json` 으로 나옵니다

---
- **The app is now called GripOn** (formerly ControlNow). Your settings and records carry over, and the shortcuts are renamed when you update. The command is now `gripon`; `controlnow` keeps working
- New icon, new startup animation and a new accent colour
- **Reopen after updating** (Settings › Updates): when off, it only installs the new version and does not open the app again
- **Command line**: `gripon status --json` tells whether the app is running or paused, the connected controllers and the current profile; `gripon pause` and `gripon resume` control the running app. `profiles` and `bindings` support `--json` too

## 1.6.0 (2026-12-24) — 새 테마 네 가지 · Four new themes
- **라이트 플러스 · 다크 플러스**: 미리 만든 색 묶음을 고르거나 색 · 모서리 · 간격을 바꿔 나만의 팔레트로 저장하고, 코드로 주고받을 수 있습니다 (설정 › 화면)
- **클로드 에디션 라이트 · 다크**: 컨트롤러 설정을 제목과 조절 항목 두 단으로 나눠, 버튼 배치를 훑어보기 쉽습니다
- 비어 있던 왼쪽 메뉴 아이콘을 채웠습니다
- 키보드로 버튼 · 목록 상자 · 슬라이더를 모두 다룰 수 있습니다
- 기본 테마는 그대로 자동(심플 라이트 · 심플 다크)입니다

---
- **Light Plus and Dark Plus**: pick a ready-made palette, or change colours, corners and spacing, save your own and share it as a code (Settings › Display)
- **Claude Edition light and dark**: controller settings sit in two columns, so button layouts are easier to scan
- The side menu now has its icons, which were missing
- Buttons, drop-down lists and sliders all work from the keyboard
- The default stays Auto (Simple light / Simple dark)

## 1.5.0 (2026-12-22) — 부팅 애니메이션 · Startup animation
- **앱을 켤 때 짧은 부팅 애니메이션**: 게임패드가 좌우로 기울고 단추가 눌립니다. 이어서 로고 자리에서 원이 열리며 바로 앱 화면이 나옵니다 (약 1.5초)
- **끄기**: 설정 › 화면 의 부팅 애니메이션 항목. 클릭하거나 키를 누르면 그때만 건너뜁니다. Windows 의 애니메이션 효과를 꺼 두었으면 나오지 않습니다

---
- **A short startup animation**: the gamepad tilts left and right and a button is pressed, then a circle opens from the logo onto the app (about 1.5 s)
- **Turn it off** with the startup animation switch in Settings › Display. Click or press a key to skip it once. It does not play when animation effects are off in Windows

## 1.4.0 (2026-12-22) — 앱 안에서 업데이트 · In-app updates
- **ControlNow 업데이트 창**: 새 버전 확인 → 달라진 점 → 받기 → 설치 → 다시 열기까지 브라우저를 열지 않고 앱 안에서 끝납니다. ControlNow 에 맞는 안내가 나오고, '끝낼 때 설치' 와 '이 버전 건너뛰기' 를 고를 수 있습니다
- 설치 권한 요청을 취소하면 앱을 끄지 않고 지금 버전을 그대로 씁니다

---
- **ControlNow update window**: check, read what changed, download, install and reopen without leaving the app or opening a browser. It shows guidance written for ControlNow, plus "Install on exit" and "Skip this version"
- Cancelling the administrator prompt now leaves the app running on the current version

## 1.3.1 (2026-12-22) — 깜빡임 · 끊김 고침 · Flicker fixes
- **페이지를 바꿀 때 깜빡이던 것 고침**: 예전에는 덜 그려진 화면이 최대 0.1초 동안 조각조각 보였습니다. 이제 다 그린 뒤 한 번에 바뀝니다
- **창이 사라졌다 나타나지 않음**: 테마 · 언어 · 모니터 배율이 바뀔 때 새 창을 다 그린 뒤 바꿔 끼웁니다. 알림 영역에 있거나 최소화한 창은 저절로 튀어나오지 않고, 다른 프로그램(게임)을 쓰는 중이면 포커스를 가져오지 않으며, 최대화한 창은 그대로 최대화됩니다
- 게임 전체 화면 전환처럼 배율이 잠깐 바뀔 때 여러 번 다시 그리지 않음 · 같은 페이지를 다시 그려도 보던 자리 유지
- **알림 영역 아이콘이 없어졌다 생기지 않음**: 탐색기가 다시 시작되거나 화면 배율이 바뀌어도 아이콘을 다시 넣고 (관리자 권한으로 켠 경우 포함), 끝낼 때 남는 유령 아이콘을 지웁니다
- 알림 영역으로 시작할 때 창이 한순간 번쩍이던 것 고침

---
- **No more flicker when switching pages**: half-drawn pages used to show for up to 0.1 s; the new page now appears all at once
- **The window no longer vanishes and comes back** when the theme, language or monitor scale changes. Hidden or minimized windows stay put, focus is not taken from the app or game you are using, and maximized windows stay maximized
- Brief scale changes (a game going full screen) no longer redraw the window several times; refreshing a page keeps your scroll position
- **The notification area icon stays**: it is put back when Explorer restarts or the scale changes (also when running as administrator), and no ghost icon is left after exit
- No window flash when starting in the notification area

## 1.3.0 (2026-12-18) — 처음 설정 마법사 · First-run setup
- 새 기능: **처음 설정 마법사** — 처음 켤 때 한 번 6단계로 안내: ① 모양(테마 · 언어) → ② 시작(로그인할 때 시작 · 진동 · 배터리 알림 · 업데이트 확인 · 필요하면 관리자 권한으로 다시 시작) → ③ 조작(컨트롤러 연결 상태 · 스틱 역할 · 마우스 빠르기 · 스크롤 방향 · 게임 중 자동 멈춤 · 기본 배치) → ④ 연동(ReNow · DeckNow PIN 연결) → ⑤ 실험실(경고와 함께 켜고 끄기, 시스템 튜닝은 원래의 경고 창을 그대로 거침) → ⑥ 끝(요약)
  - 모든 단계 **건너뛰기**(Y) 가능, 마지막에 '시작하기'. 바꾸지 않으면 아무 설정도 바뀌지 않음. 중간에 닫아도 다시 뜨지 않으며, 업데이트한 뒤에도 한 번 본 뒤에는 뜨지 않음
  - **컨트롤러로 조작**: 마법사가 앞에 있는 동안은 컨트롤러가 마우스 대신 마법사를 움직임 — 방향 · 왼쪽 스틱 = 이동(꾹 누르면 반복), ←→ = 값 바꾸기, A = 고르기, B · LB = 뒤로, Y = 건너뛰기, Start · RB = 다음, 오른쪽 스틱 = 스크롤. 마법사를 닫을 때 누르고 있던 버튼은 무시
  - 키보드: ↑↓ · Tab = 이동, ←→ = 값 바꾸기, Enter · Space = 고르기, PageUp/PageDown = 단계, Esc = 닫기
  - '설정 › **처음 설정 다시**'로 언제든 다시 열기. `ControlNow.exe --setup [단계]` 로도 열 수 있음 (알림 영역으로 시작했으면 창을 처음 열 때 뜸)

---

- New: **First-run setup wizard** — shown once on first start, in 6 steps: ① Look (theme, language) → ② Startup (start at sign-in, vibration, battery alert, update check, restart as administrator if needed) → ③ Controls (controller status, stick roles, mouse speed, scroll direction, auto-pause in games, default layout) → ④ Integrations (ReNow, DeckNow PIN pairing) → ⑤ Labs (with the warning; System tuning still goes through its original warning dialog) → ⑥ Done (summary)
  - Every step can be **skipped** (Y), with 'Get started' at the end. Nothing changes unless you change it. Closing it midway counts as seen; it doesn't come back after updates once seen
  - **Controller navigation**: while the wizard is in front, the controller drives the wizard instead of the mouse — D-pad / left stick = move (repeats when held), ←→ = change value, A = choose, B / LB = back, Y = skip, Start / RB = next, right stick = scroll. A button still held when the wizard closes is ignored
  - Keyboard: ↑↓ / Tab = move, ←→ = change value, Enter / Space = choose, PageUp/PageDown = step, Esc = close
  - Reopen any time from 'Settings › **Run setup again**', or with `ControlNow.exe --setup [step]` (if started in the notification area, it appears when the window is first opened)

## 1.2.1 (2026-12-18) — 업데이트 확인 · Update check
- 업데이트 확인이 사이트의 releases.json 을 먼저 읽어 GitHub 요청 한도(403)에 덜 걸립니다 (3시간 이내 정보는 그대로 쓰고, 아니면 GitHub 에 물어봄).
---
- Update checks read the site's releases.json first, so they hit GitHub's rate limit (403) less often (data under 3 hours old is used as is, otherwise GitHub is asked).

## 1.2.0 — 2026-12-18
- 실험실 (기본 꺼짐): 🧪 **빠른 입력 읽기** — 컨트롤러를 약 4 ms 마다 읽어(기본 약 16 ms) 입력 지연을 줄임. 이 앱 안의 고해상도 타이머만 쓰고 시스템 타이머는 바꾸지 않음
- 실험실 › **시스템 튜닝** (새, 기본 꺼짐) — Windows 설정을 바꾸는 실험. 켤 때 바꾸는 키 · 값, 생길 수 있는 문제, 되돌리는 법을 경고 창으로 보여 주고 '이해했고 켭니다'를 눌러야 켜짐. 바꾸기 전 값을 따로 백업해 두고 끄면 정확히 되돌림
  - 🧪 ⚙ **가이드 버튼이 Xbox Game Bar 를 열지 않게** — `HKCU\Software\Microsoft\GameBar › UseNexusForGameBarEnabled = 0`
  - 🧪 ⚙ **Windows 포인터 가속 끄기** — '포인터 정확도 높이기'가 ControlNow 가속 위에 겹치지 않게 (`HKCU\Control Panel\Mouse › MouseSpeed · MouseThreshold1 · MouseThreshold2 = 0`, SPI_SETMOUSE)
  - 🧪 ⚙ **USB 선택적 절전 끄기** — 컨트롤러 · 무선 수신기 끊김 · 첫 입력 지연 방지 (현재 전원 계획, 전원 연결 · 배터리 모두. 문구 입력 확인)
- 새 기능: '설정 › 실험실 › **모두 되돌리기**' (실험실 페이지에도) — 실험 기능을 모두 끄고 바꾼 Windows 설정을 원래 값으로. CLI `controlnow labs` · `controlnow labs restore`. 설정을 지워 실험이 꺼졌는데 백업이 남아 있으면 다음 실행 때 자동으로 되돌림

---

- Labs (off by default): 🧪 **Fast input polling** — reads the controller about every 4 ms (normally about 16 ms) to cut input delay. Uses a high-resolution timer inside this app only; the system timer is not changed
- Labs › **System tuning** (new, off by default) — experiments that change Windows settings. Turning one on shows a warning with the keys and values it changes, possible problems and how to undo, and only turns on after 'I understand, turn on'. The previous values are backed up separately and restored exactly when turned off
  - 🧪 ⚙ **Stop the Guide button from opening Xbox Game Bar** — `HKCU\Software\Microsoft\GameBar › UseNexusForGameBarEnabled = 0`
  - 🧪 ⚙ **Turn off Windows pointer acceleration** — so 'Enhance pointer precision' isn't stacked on ControlNow's acceleration (`HKCU\Control Panel\Mouse › MouseSpeed · MouseThreshold1 · MouseThreshold2 = 0`, SPI_SETMOUSE)
  - 🧪 ⚙ **Turn off USB selective suspend** — prevents controller / wireless receiver dropouts and a slow first input (current power plan, plugged in and on battery; typed confirmation)
- New: 'Settings › Labs › **Revert all**' (also on the Labs page) — turns off all experiments and restores the Windows settings they changed. CLI `controlnow labs` · `controlnow labs restore`. If settings were cleared while a backup remains, it is restored automatically on the next start

## 1.1.0 — 2026-12-18
- 새 기능: **앱별 프로필** — 맨 앞 프로그램에 따라 버튼 배치가 자동으로 바뀜 (버튼 탭에서 만들고, 쓸 프로그램을 적음). 프로필이 있는 앱은 전체 화면이어도 자동 멈춤하지 않음. CLI `controlnow profiles`
- 새 기능: **꾹 누르기 동작** — 버튼마다 꾹 누를 때 할 다른 동작 (누름으로 볼 시간 0.25 ~ 1.5초)
- 새 기능: **정밀 모드** — 'ControlNow › 정밀 모드'를 건 버튼을 누르는 동안 커서가 느려짐 (빠르기 비율은 스틱 · 트리거 탭)
- 새 기능: **배터리 부족 알림** — 무선 컨트롤러 배터리가 '낮음' 이하로 떨어지면 한 번 알림 (설정에서 끌 수 있음)
- 실험실 (기본 꺼짐): 🧪 커서 부드럽게 · 🧪 오른쪽 스틱 튕기기 제스처 · 🧪 누를 때 진동 · 🧪 화면 끝 넘기기
- 고침: 영어 화면에서 버튼 이름 · 연동 안내 등 일부 글이 한국어로 남던 문제, '&' 가 밑줄로 보이던 메뉴 이름

---

- New: **Per-app profiles** — the button layout switches automatically with the program in front (create them in the Buttons tab and list the programs). Apps with a profile don't auto-pause even in full screen. CLI `controlnow profiles`
- New: **Long-press actions** — a second action per button when held (long-press time 0.25–1.5 s)
- New: **Precision mode** — while a button set to 'ControlNow › Precision mode' is held, the cursor slows down (ratio in Sticks and triggers)
- New: **Low battery alert** — notifies once when a wireless controller drops to low battery (can be turned off in Settings)
- Labs (off by default): 🧪 Smooth cursor · 🧪 Right stick flick gestures · 🧪 Vibrate on press · 🧪 Screen edge wrap
- Fixed: some text (button names, integration hints) stayed in Korean in the English UI, and '&' showed as an underline in menu names

## 1.0.2 — 2026-12-18
- 고침: 다른 프로세스(명령 줄 · 관리자로 다시 실행 등)가 바꾼 설정을 켜져 있는 앱이 몰랐고, 나중에 저장하면서 그 값을 덮어쓰던 문제 (설정 파일이 바뀌면 다시 읽고, 저장 직전에도 다시 읽음)

## 1.0.1 — 2026-12-16
- 고침: 창을 열거나 페이지를 바꿀 때 잠깐 검은 화면 · 반쯤 그린 회색 칸으로 깨져 보이던 문제 (다 그린 뒤 한 번에 보이도록)

## 1.0.0 — 2026-12-11
- 첫 출시: Xbox 컨트롤러(XInput, 가이드 버튼 포함)로 PC 조작 — 왼쪽 스틱 마우스(빠르기 · 가속 곡선 · 데드존), 오른쪽 스틱 스크롤(휠 한 칸 단위), 방향키 모드
- 버튼마다 동작: 마우스 버튼 · 키/단축키(꾹 누르면 반복) · 글자 입력 · 매크로 · 미디어/볼륨 · 화면 밝기 · Windows(화상 키보드 · 작업 보기 · 잠금 · 모니터 끄기 …) · 프로그램 실행
- 매크로: key · down · up · text · wait · click · move · wheel 를 한 줄에 하나씩, 저장할 때 틀린 줄 알림
- 연동: ReNow(리플레이 저장 · 최근 30초 · 버퍼 켜기/끄기, 로컬 API) · DeckNow(PIN 으로 연결해 덱 버튼 누르기)
- 가이드 버튼이나 Back + Start 1초로 켜기 · 끄기(진동), 전체 화면 게임이 앞에 있으면 자동 멈춤
- 알림 영역 · 로그인할 때 시작, CLI(status · bindings · bind · run · macros), 심플 다크 / 라이트(자동), 한국어 / English, 자체 자동 업데이트, 버그 리포트 · 문의 · 후원

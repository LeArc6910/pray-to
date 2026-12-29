# 버전과 업데이트 (2026-12-28)

> 사용자: "윈도우랑 안드로이드 빌드 자동화 만들어줘. 그리고 앞으로 내가 게임을 수정했을 때 업데이트를 어떤식으로 할건지도 말해줘. 정식출시 버전을 1.0 으로 잡고 개발할거야"

게임을 고친 뒤 하는 사람에게 닿기까지의 순서, 버전 번호, 안드로이드 서명 키, 저장이 이어지는 규칙. 빌드 설정과 로컬 빌드는 `Docs/NativeBuild.md`, 웹 데모는 `Docs/WebDemo.md`.

## 한눈에

| | 1.0 전(지금) | 1.0부터 |
|---|---|---|
| 웹 데모 | main에 올리면 저절로 바뀐다. 새로고침하면 새 버전 | 그대로 |
| Windows | 새 zip을 받아 폴더째 바꾼다. 저장은 그대로 | Steam이 저절로 바꾼다(Steam에 낼 경우) |
| 안드로이드 | 새 APK를 받아 그 위에 깐다. **서명 키를 넣은 뒤부터** 저장이 그대로 | Google Play가 저절로 바꾼다(Play에 낼 경우) |

게임 안에는 "새 버전이 나왔습니다"를 알리는 기능이 아직 없다. 1.0 전에는 새 버전이 나왔다는 것을 사람이 알려 주어야 한다. 협동에서만 버전이 다르면 누가 업데이트할지 나온다.

## 버전 번호

저장소 맨 위의 `VERSION` 파일 하나가 정한다(지금 0.192.0). 정식 출시가 **1.0.0**이고 그 전은 `0.x.y`다.

- 빌드가 이 파일을 읽어 Unity의 `bundleVersion`에 넣는다(`Client/Editor/GameVersion.cs`, `ProjectSetup.SetUp`이 부른다. 웹·Windows·안드로이드·로컬 모두). `ProjectSettings`에 적힌 1.0은 쓰이지 않는다. 로컬이 명령 한 줄을 돌리면 그 값도 맞춰진다
- 보이는 곳: 시작 화면 오른쪽 아래, 문제 신고 글의 "버전" 줄(통신 버전도 함께), 빌드 파일 이름
- 안드로이드 `versionCode`는 빌드할 때의 시각(2026-01-01부터의 분)이라 늘 커진다. 손으로 올리지 않는다. 안드로이드는 이 숫자가 작아지면 덮어 설치를 거절하므로, 예전 코드를 다시 빌드해도 깔린다

### 통신 버전과의 관계

`Protocol.Version`(`Core/Net/Protocol.cs`)은 함께 플레이할 수 있는지를 정한다. **`VERSION`의 앞 두 숫자는 늘 통신 버전의 앞 두 숫자와 같다.** 그래서 앞 두 숫자가 같으면 함께할 수 있다고 보면 된다.

| 고친 것 | `Protocol.Version` | `VERSION` |
|---|---|---|
| 규칙, 시트, 통신 메시지 | 0.191.0 → 0.192.0 | 0.191.3 → 0.192.0 |
| 그림, 소리, 화면, 버그(규칙이 안 바뀌는 것) | 그대로 | 0.190.3 → 0.190.4 |
| 정식 출시 | 1.0.0 | 1.0.0 |

끝 숫자는 빌드를 내보낼 때만 올려도 된다. `VersionTests`가 형식과 앞 두 숫자를 지켜 하나만 올리면 테스트가 실패한다.

### 협동에서 버전이 다르면

- 앞 두 숫자가 다르면 참가가 거절되고 누가 업데이트할지 나온다: "내 게임을 업데이트하세요" 또는 "호스트가 게임을 업데이트해야 합니다"(`Protocol.VersionRefusal`, `Docs/CrossPlay.md`). 저장에는 아무 일도 없다
- 끝 숫자만 다르면 함께할 수 있다
- 웹 데모는 main을 따라 바로 바뀌므로, 규칙이 바뀐 날부터 며칠 전 앱과는 함께하지 못한다. 규칙을 바꾼 것을 올렸으면 앱도 새로 빌드한다
- 스토어는 사람마다 업데이트되는 때가 달라 며칠은 버전이 섞인다. 출시 뒤에는 규칙이 바뀌는 업데이트를 모아서 내는 것이 좋다

## 게임을 고쳤을 때 하는 일

1. 고친 것을 main에 올린다. 테스트가 돌고 웹 데모가 바뀐다
2. 앱으로 해 볼 때: Actions > **Native build** > **Run workflow**(https://github.com/LeArc6910/pray-to/actions/workflows/native-build.yml ). 끝난 실행 아래쪽 Artifacts에서 `pray-to-<버전>-windows`와 `pray-to-<버전>-android`를 받는다. Windows는 10분, 안드로이드는 26~32분 걸렸다(2026-12-28). 안드로이드는 대부분 C++ 컴파일이라 캐시가 있어도 줄지 않는다. 2주 뒤 지워진다. 저장소가 공개라서 GitHub에 로그인한 사람은 누구나 받을 수 있다. 빌드가 끝나면 **Run test**가 이어서 그 빌드를 켜고 스스로 놀게 해 오류를 찾는다(`Docs/Playtest.md`의 실행 시험). 실패해도 릴리즈는 막지 않으니, 초안을 Publish하기 전에 그 결과를 본다
3. 나눠 줄 버전일 때: `VERSION`을 올려 main에 넣고, 그 커밋에 같은 번호의 태그를 단다. 이것은 사람이 하거나 사람이 말했을 때만 한다

   ```
   git tag v0.191.0
   git push origin v0.191.0
   ```

4. 태그가 올라가면 두 빌드를 만들어 **Releases에 초안**으로 올린다(https://github.com/LeArc6910/pray-to/releases ). 초안은 저장소에 쓸 수 있는 사람만 본다. 받아서 해 보고, "바뀐 것"을 적고, **Publish release**를 사람이 누르면 누구나 받을 수 있다
5. 태그와 `VERSION`이 다르면 빌드가 멈춘다. 같은 태그를 다시 돌리면 초안의 파일만 바뀌고, 이미 공개한 버전은 바꾸지 못한다(번호를 올려 새로 낸다)

### 1.0 전에 받은 사람이 업데이트하는 법

- **Windows**: 게임을 끄고, 새 zip을 풀어 옛 폴더 대신 쓴다. 저장은 게임 폴더가 아니라 `%USERPROFILE%\AppData\LocalLow\DefaultCompany\pray-to\saves`에 있어 그대로다. 서명하지 않은 실행 파일이라 처음 켤 때 Windows가 경고할 수 있다([추가 정보] > [실행])
- **안드로이드**: 새 APK를 열어 그 위에 깐다. 지우고 깔면 저장이 사라진다
- **시험용 APK**(파일 이름 끝이 `-test`): 서명 키를 넣기 전의 빌드. 빌드마다 키가 달라 **덮어 설치할 수 없다**. 지우기 전에 시작 화면 [저장 데이터]에서 [전부 내보내기]를 하고, 새로 깐 뒤 가져온다

## 서명 키

안드로이드는 같은 키로 서명한 앱만 업데이트로 받아 준다. 그래서 키 하나를 만들어 계속 쓴다. 키와 비밀번호는 저장소·로그·받는 파일 어디에도 없고, 사람의 컴퓨터와 GitHub 비밀 값에만 있다.

### 만들어 넣기(처음 한 번, 사람)

저장소 맨 위에서:

```
powershell -ExecutionPolicy Bypass -File DevTools/Local/android-key.ps1     # Windows
DevTools/Local/android-key.sh                                               # macOS·Linux·Git Bash
```

- 필요한 것: keytool(Unity의 Android Build Support 아래 OpenJDK에 들어 있다. 또는 JDK 17), GitHub CLI(`gh auth login`까지)
- 홈 폴더의 `pray-to-keys`에 키(`pray-to.keystore`)와 무작위 비밀번호(`github-secrets.env`)를 만들고, GitHub 비밀 값 `ANDROID_KEYSTORE_BASE64`와 `ANDROID_KEYSTORE_PASSWORD`로 올린다. 비밀번호는 화면에 나오지 않는다
- gh가 없으면 키만 만들고, 손으로 넣을 곳을 알려 준다
- 끝나면 `pray-to-keys` 폴더를 **통째로 다른 곳에 백업한다**(USB, 비밀번호 관리자). GitHub에 넣은 비밀 값은 다시 꺼내 볼 수 없어 백업이 되지 않는다
- 새 컴퓨터에서는 백업한 폴더를 홈에 되돌려 놓으면 된다. 로컬 Unity 빌드도 이 폴더가 있으면 같은 키로 서명해, 로컬 APK와 받은 APK가 서로 덮인다

빌드 결과 화면의 "서명 키 지문"이 스크립트가 알려 준 지문과 같으면 그 키로 서명한 것이다. 지문은 비밀이 아니다.

### 비밀을 지키는 방법

- 비밀 값은 안드로이드 빌드 단계에만 넘긴다. 키는 프로젝트 밖 임시 폴더에 풀고, 빌드가 끝나면 지운다
- Unity가 비밀번호를 적는 중간 폴더(`Library/Bee`)를 지우고, 남은 폴더와 결과물에 비밀번호가 없는지 찾아본다. 있으면 빌드를 실패시키고 아무것도 올리지 않는다(`.github/scripts/build-native.sh`)
- 다른 사람의 PR에서는 이 워크플로가 돌지 않는다
- `.gitignore`가 키 파일과 `github-secrets.env`를 막는다

### 잃거나 새면

- **키나 비밀번호를 잃으면**(백업도 없으면): 되찾을 방법이 없다. 새 키로 만든 앱은 깔려 있는 앱 위에 깔리지 않아, 모두가 저장을 내보내고, 지우고, 새로 깔고, 가져와야 한다. 새 키는 `-NewKey`(sh는 `--new-key`)로 만든다. GitHub의 비밀 값이 남아 있는 동안은 자동 빌드만은 계속 같은 키로 나온다
- **남에게 새면**: 그 사람이 만든 가짜 앱이 우리 앱 위에 깔릴 수 있다. 새 키로 바꾸고 위와 같이 다시 깔게 한다
- Google Play에 낸 뒤에는 Google이 앱 서명 키를 지니므로, 올릴 때 쓰는 키(업로드 키)는 잃어도 Play Console에서 바꿀 수 있다

## 출시 뒤 (1.0부터)

아직 만든 것은 없다. 스토어 계정이 생기면 지금 워크플로에 올리는 단계를 더한다. 스토어 규칙은 자주 바뀌므로 그때 다시 확인한다(아래는 2026-12-28에 찾아본 것).

### Steam (Windows)

- 앱마다 100달러를 내고, 스토어 페이지와 빌드 심사를 받는다
- 빌드는 SteamPipe로 올린다. 시험 가지(beta branch)에 먼저 올려 해 보고, 모두에게 가는 기본 가지(default)는 사람이 Steamworks에서 눌러 바꾼다(자동으로 바꿀 수 없다)
- 하는 사람은 아무것도 안 한다. Steam이 바뀐 부분만 받는다
- 저장 위치는 Steam 밖의 zip과 같아서, 전에 하던 사람도 이어진다(회사 이름을 그대로 둘 때. 아래 "정할 것")

### Google Play (안드로이드)

- APK가 아니라 **AAB**로 올린다. 빌드 스크립트에 `EditorUserBuildSettings.buildAppBundle`을 켜는 길을 더하면 된다. 개발자 등록비 25달러
- 2023-11-13 뒤에 만든 개인 계정은 시험하는 사람 12명이 14일 이어서 참여한 비공개 시험을 마쳐야 공개할 수 있다. 출시 날짜보다 한두 달 먼저 시작한다
- 사람에게 가는 앱의 서명은 Google이 한다(Play 앱 서명). 가만히 두면 Google이 새 키를 만들고, 그러면 우리가 나눠 준 APK와 서명이 달라 **그 위에 깔리지 않는다**. 첫 공개 전에 **우리 키를 앱 서명 키로 올리면** 서명이 같아져 나눠 준 APK에서 바로 넘어갈 수 있다. 올리는 데 쓰는 업로드 키는 따로 새로 만든다
- 그래도 시험 APK에서 옮기는 사람에게는 먼저 저장을 내보내라고 알린다. 우리 키를 올리지 못했거나 `-test` APK를 쓰던 사람은 내보내기 → 지우기 → Play에서 설치 → 가져오기를 해야 한다
- 그 뒤로는 Play가 저절로 업데이트한다. `versionCode`는 지금 방식 그대로 쓴다

### 스토어 밖 APK

Google이 확인된 개발자의 앱만 쉽게 깔리게 바꾸고 있다. 2026-09-30부터 브라질·인도네시아·싱가포르·태국, 2027년에 나머지 나라로 넓힌다. 한국의 날짜는 확인하지 못했다. 그 뒤로 등록하지 않은 APK는 ADB나 여러 단계를 거치는 길로만 깔린다. 1.0 전에도 APK를 널리 나눠 주려면 Android 개발자 확인(앱 아이디와 서명 키 등록)이 필요해질 수 있다.

## 저장이 이어지는 규칙

업데이트는 하던 캐릭터와 월드를 그대로 읽어야 한다. 자세한 형식은 `Docs/Saving.md`.

1. 저장 형식을 바꾸면 형식 번호(`CharacterSave.FormatVersion` 등)를 올리고, **앞 번호를 읽는 길을 남긴다**. 지금 캐릭터 31, 월드 19, 지도 2, 묶음 1이고 모두 처음 번호부터 읽는다
2. 아이템·몬스터·칸은 시트 순번이 아니라 id로 적는다. 나눠 준 버전에 있던 id는 바꾸지 않는다. 지우면 그 아이템만 빠지고 나머지는 읽힌다
3. **새 저장을 옛 게임으로 열 수는 없다.** 형식 번호가 더 크면 읽기를 거절한다. 그래서 업데이트한 뒤 옛 버전으로 돌아가는 것은 약속하지 않는다
4. 크게 바꾸기 전에는 [전부 내보내기]를 안내한다

시험:

- 형식마다 앞 번호를 읽는 시험이 전부터 있다. 지금 코드가 만든 바이트를 옛 꼴로 잘라 만든 것이라 진짜 옛 파일은 아니었다
- 2026-12-28부터 **실제 저장본 표본**을 둔다: `DevTools/Game.Core.Tests/SaveSamples/<버전>.bytes`를 지금 게임이 읽는지 `SaveSampleTests`가 본다. 지금은 0.190.0 하나다
- 태그를 달 때마다 표본을 하나 더한다. 있는 표본은 고치거나 지우지 않는다:

  ```
  dotnet test DevTools/Game.Core.Tests --filter WriteTodaysSample -- NUnit.ExplicitMode=None
  ```

## 사람이 정할 것

둘 다 **지금은 바꾸지 않았다.** 나눠 준 뒤에 바꾸면 저장 위치나 앱이 달라지므로, 첫 배포 전에 정하는 것이 가장 싸다.

### 회사 이름 (`companyName`, 지금 `DefaultCompany`)

Windows 저장 위치 `AppData\LocalLow\<회사 이름>\pray-to`에 들어간다. 안드로이드 저장 위치에는 영향이 없다. 바꿀 때 필요한 것:

- `ProjectSettings`의 `companyName`(로컬이 고치거나, `GameVersion.Apply`처럼 빌드 스크립트가 넣는다)
- 이미 나눠 준 뒤라면: 새 위치에 저장이 없고 옛 위치에 있으면 한 번 복사해 오는 코드와 그 시험. 없으면 저장이 사라진 것처럼 보인다
- 웹 데모의 브라우저 저장도 이어지는지 확인한다
- 게임 이름(`productName`)도 같은 경로에 들어가므로 함께 정한다

### 안드로이드 앱 아이디 (지금 `com.prayto.game`)

폰은 아이디가 다르면 다른 앱으로 본다. Google Play에 한 번 올리면 영영 못 바꾼다. 바꿀 때 필요한 것:

- `NativeBuild.cs`의 아이디 한 줄
- 이미 나눠 준 뒤라면: 새 앱이 옛 앱 옆에 따로 깔린다. 저장은 내보내기·가져오기(또는 클라우드 저장)로 옮긴다
- 스토어에 올리기 전에 같은 아이디를 쓰는 앱이 없는지 확인한다

## 근거 (2026-12-28에 찾아봄)

- Play 앱 서명: https://support.google.com/googleplay/android-developer/answer/9842756 , https://developer.android.com/studio/publish/app-signing
- 개인 계정의 비공개 시험: https://support.google.com/googleplay/android-developer/answer/14151465
- Android 개발자 확인: https://support.google.com/android-developer-console/answer/16561738 , https://android-developers.googleblog.com/2026/03/android-developer-verification-rolling-out-to-all-developers.html
- Steam: https://partner.steamgames.com/doc/sdk/uploading , https://partner.steamgames.com/doc/gettingstarted/appfee

# CODE: DROP

> 방향키 코드로 지원 물자를 호출하며 임무를 완수하고 탈출하는 3D 탑다운 슈팅 게임

<!-- 대표 이미지 또는 플레이 GIF를 이 줄 아래에 드래그해서 넣어 주세요 -->

## 프로젝트 정보

| 항목 | 내용 |
| --- | --- |
| 개발 기간 | 2026.11.05 ~ 2026.11.29 |
| 개발 인원 | 1인 (메타플밍 15기 개인 프로젝트) |
| 장르 | 3D 탑다운 액션 슈팅 |
| 레퍼런스 | HELLDIVERS (2015) |
| 개발 엔진 | Unity 6 (6000.3.9f1), URP |
| 개발 언어 | C# |
| 주요 기술 | Input System, AI Navigation(NavMesh), ScriptableObject, AudioMixer |
| 플랫폼 | PC (Windows) |
| 버전 관리 | Git / GitHub |

<!-- 플레이 영상이나 빌드 링크가 있으면 여기에 추가해 주세요
- [플레이 영상](링크)
- [게임 다운로드](링크)
-->

## 게임 플레이

**로드아웃 → 적 10마리 처치 → 탈출 비콘 호출 → 헬기 도착까지 생존 → 탈출**

1. 주무기 1종과 스트라타젬 2종을 선택합니다.
2. 적 10마리를 처치하면 탈출 비콘이 나타납니다.
3. 비콘에 무작위 6자리 방향 코드를 입력해 헬기를 호출합니다. 이때부터 맵의 모든 적이 플레이어를 추격합니다.
4. 헬기가 떠나기 전에 탑승하면 성공, 체력이 0이 되거나 탑승하지 못하면 실패입니다.

<!-- 추천 이미지: 로드아웃 화면 / 스트라타젬 코드 입력 / 헬기 탈출 -->

### 조작

| 입력 | 동작 |
| --- | --- |
| `W` `A` `S` `D` | 이동 |
| 마우스 이동 / 좌클릭 | 조준 / 발사 |
| `R` | 재장전 |
| `1` / `2` | 주무기 / 권총 교체 |
| `Left Ctrl` + 방향키 | 스트라타젬 및 탈출 코드 입력 |
| 마우스 우클릭 | 스트라타젬 비콘 투척 |

### 무기와 스트라타젬

| 무기 | 특징 |
| --- | --- |
| Rifle | 빠른 연사 |
| ShotGun | 한 번에 10발을 부채꼴로 발사 |
| Sniper | 높은 피해량, 적을 관통하는 탄환 |
| Pistol | 예비 탄창이 무제한인 기본 보조 무기 |

| 스트라타젬 | 코드 | 효과 | 제한 |
| --- | --- | --- | --- |
| Tower | ↑ ↓ ← → | 가까운 적을 자동 공격하는 포탑 | 3회 |
| Ammo | → ← ↓ ↑ | 예비 탄창 보급 | 무제한, 쿨타임 30초 |
| Bomb | ↑ ← ↓ → | 지정 위치 폭격 | 2회 |

## 핵심 구현

### 1. 스트라타젬 시스템

코드 입력부터 효과 실행까지를 단계별로 나누어 구현했습니다.

```mermaid
flowchart LR
    A[코드 입력] --> B[쿨타임·횟수 확인]
    B --> C[비콘 투척]
    C --> D[착지 후 대기]
    D --> E[보급품 낙하]
    E --> F[효과 실행]
```

공통 데이터와 실행 메서드를 추상 클래스 `StratagemEffect`로 묶고, 효과별 동작만 하위 클래스에서 구현했습니다. 호출하는 쪽은 효과의 종류를 몰라도 `Apply()`만 실행하면 됩니다.

```csharp
public abstract class StratagemEffect : ScriptableObject
{
    // 이름, 코드, 쿨타임, 사용 횟수, 대기 시간 ...
    public abstract void Apply(Vector3 position);
}

public class Tower : StratagemEffect
{
    [SerializeField] private GameObject _tower;

    public override void Apply(Vector3 position)
    {
        Instantiate(_tower, new Vector3(position.x, 0, position.z), Quaternion.identity);
    }
}
```

- 변하지 않는 설정값은 `ScriptableObject`에, 쿨타임과 사용 횟수 같은 런타임 상태는 `Stratagem` 컴포넌트에 분리
- 입력 중인 코드와 일치하는 방향 아이콘을 실시간으로 초록색으로 표시

자세한 설계는 [스트라타젬 기술 문서](Docs/Systems/Stratagem.md)에 정리했습니다.

### 2. 상태 머신 기반 적 AI

`IEnemyState`(`Enter` / `Execute` / `Exit`)를 기준으로 상태를 클래스로 분리했습니다. 대기·순찰·사망은 공통으로 사용하고, 추격과 공격은 근거리·원거리 적이 각자의 상태를 갖습니다.

```mermaid
stateDiagram-v2
    [*] --> Idle
    Idle --> Patrol: 감지 범위 진입
    Patrol --> Chase: 시야각 안에서 발견
    Chase --> Attack: 공격 범위 진입
    Attack --> Chase: 공격 범위 이탈
    Chase --> Patrol: 감지 범위 이탈
    Patrol --> Dead: 체력 0
    Chase --> Dead: 체력 0
    Attack --> Dead: 체력 0
```

- 거리와 벡터 내적으로 시야각을 계산해 플레이어 발견 여부 판정
- 원거리 적은 `Physics.Linecast`로 벽을 확인하고, 가려져 있으면 사격하지 않고 추격
- 공격을 받거나 탈출 헬기가 호출되면 시야와 관계없이 플레이어 추격
- 스폰과 순찰 지점은 `NavMesh.SamplePosition`과 경로 계산으로 도달 가능한 위치만 사용

### 3. CSV 기반 데이터 관리

무기, 적, 스트라타젬의 수치를 CSV로 분리하고, 실행 시 `TableParser`가 읽어 각 `ScriptableObject`에 적용합니다. 코드를 수정하지 않고 CSV에서 주요 밸런스 수치를 조정할 수 있습니다.

`CSV → TableParser → ScriptableObject → 게임 오브젝트`

### 4. 미션과 탈출

- 처치 수에 따른 미션 진행과 단계별 미션 UI 갱신
- 매번 무작위로 생성되는 탈출 코드와 입력 순서 검증
- 플레이 시간, 처치 수, 스트라타젬 사용 횟수를 보여주는 결과 화면

## 문제 해결

### 1. 원거리 적이 벽 뒤의 플레이어를 계속 공격하는 문제

**문제**
플레이어가 벽 뒤에 숨어도 원거리 적이 다가오지 않고 제자리에서 벽만 계속 공격했습니다.

**원인**
공격 여부를 시야각과 공격 범위로만 판단했습니다. 두 조건을 만족하면 사이에 벽이 있어도 공격 상태로 전환되었습니다.

**해결**
- 총구에서 플레이어까지 `Physics.Linecast`를 쏴 사이에 벽이 있는지 확인
- 벽이 있으면 공격하지 않고 추격 상태로 전환
- 벽에 막혔을 때는 추격 정지 거리를 공격 사거리(8)에서 1로 줄여, 사거리 안에서도 멈추지 않고 벽을 돌아 접근하도록 변경

```csharp
// RangeEnemy: 공격 범위 안이라도 벽이 있으면 추격
if (IsWall())
{
    EnemyStateMachine.ChangeState(RangeChaseState);
}
else
{
    EnemyStateMachine.ChangeState(RangeAttackState);
}

// RangeChaseState: 벽이 있으면 더 가까이 접근
_rangeEnemy.Agent.stoppingDistance = _rangeEnemy.IsWall() ? 1f : _rangeEnemy.AttackRange;
```

**결과**
적이 벽을 공격하는 대신 NavMesh 경로를 따라 이동하고, 플레이어와의 사이에 벽이 없어지면 다시 공격합니다.

### 2. 추격 중 사망한 적이 계속 이동하는 문제

**문제**
추격 중인 적이 죽으면 사망 애니메이션이 재생되는 동안에도 계속 이동했습니다.

**원인**
원거리 적의 추격 상태를 종료할 때 `NavMeshAgent`의 경로를 초기화하지 않아, 상태가 바뀐 뒤에도 기존 목적지로 이동했습니다. 사망한 뒤 다른 상태로 바뀌는 것을 막는 처리도 없었습니다.

**해결**
- 추격 상태의 `Exit()`에서 `ResetPath()`를 호출해 남은 경로 제거
- 상태 머신에서 사망한 적의 상태 전환 차단

```csharp
public void ChangeState(IEnemyState newState)
{
    if (_currentState == newState) return;
    if (_enemybase.IsDead) return;

    _currentState.Exit();
    _currentState = newState;
    _currentState.Enter();
}
```

사망 상태로의 전환까지 막히지 않도록, `EnemyDeadState`로 바꾼 다음에 `_isDead`를 `true`로 설정하도록 순서도 변경했습니다.

### 3. 고립된 NavMesh에 적이 배치되는 문제

**문제**
적의 스폰 위치와 순찰 지점은 무작위로 정해집니다. 그런데 건물 내부처럼 NavMesh는 있지만 바깥과 연결되지 않은 곳이 선택되면, 적이 갇히거나 도달할 수 없는 지점으로 순찰하게 됩니다.

**원인**
`NavMesh.SamplePosition`은 주변에 NavMesh가 있는지만 확인하고, 그곳까지 실제로 이동할 수 있는지는 알려주지 않습니다.

**해결**
- `SamplePosition`으로 무작위 위치 근처의 NavMesh 지점 탐색
- `CalculatePath`로 경로를 계산해 `PathComplete`인 지점만 사용
- 스폰은 맵의 기준점에서, 순찰 지점은 적의 현재 위치에서 연결 여부 확인
- 조건에 맞지 않으면 다른 위치로 다시 시도하되, 무한 반복을 막기 위해 최대 30회로 제한

```csharp
if (NavMesh.SamplePosition(randomPosition, out hit, 2f, NavMesh.AllAreas))
{
    if (NavMesh.CalculatePath(_referencePoint.position, hit.position, NavMesh.AllAreas, path))
    {
        // 기준점에서 끝까지 이동할 수 있는 위치에만 스폰
        if (path.status == NavMeshPathStatus.PathComplete)
        {
            Instantiate(_enemyPrefab, hit.position, Quaternion.identity);
            break;
        }
    }
}
```

**결과**
스폰된 적은 기준점과 연결된 영역에만 배치되고, 무작위로 정한 순찰 지점도 적이 도달할 수 있는 곳으로 제한됩니다.

## 개선할 점

- **오브젝트 풀링:** 탄환을 매번 생성하고 제거하므로, 풀링을 적용해 메모리 할당을 줄일 수 있습니다.
- **무기 구조:** 무기 이름으로 발사 방식을 분기하고 있어, 스트라타젬처럼 무기별 클래스로 분리하면 확장하기 쉬워집니다.
- **데이터 연결:** CSV 행 순서로 데이터를 연결하고 있어, ID 기준으로 바꾸면 순서가 달라져도 안전합니다.

## 프로젝트 구조

```text
Assets
├─ Data                 # 무기 · 적 · 스트라타젬 CSV
├─ ScriptableObject     # 데이터 에셋
└─ Scripts
   ├─ Core              # 게임 관리, 로드아웃, CSV 파싱
   ├─ Gameplay
   │  ├─ Enemy          # 적 AI와 상태 머신
   │  ├─ Gun            # 무기 데이터
   │  ├─ Player         # 이동, 조준, 사격, 스트라타젬 입력
   │  └─ Stratagem      # 비콘, 보급품, 효과
   ├─ Mission           # 임무와 탈출
   ├─ Sound             # BGM, 효과음, 볼륨 설정
   └─ UI
```

## 참고 사항

외부 에셋(`Assets/Imports`)은 저장소에 포함하지 않았습니다. 프로젝트를 Clone하면 일부 모델, 애니메이션, 사운드가 누락되어 보일 수 있습니다.

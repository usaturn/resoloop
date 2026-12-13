[English](DECLARATIVE.md)｜[日本語](DECLARATIVE.ja.md)

# resoloop schema v1 authoring

組み込みUIXレシピは`children`内で`{"$recipe":"button","$with":{"key":"accept","rect":{}}}`のように直接使えます。引数の仕様は既存レシピと共通で、生成されるキーには`uix-<recipe>--<key>`が接頭辞として付きます。引数の不足や余分な指定はまとめて拒否され、見た目の設定は追加されません。子ノードは、各インスタンスや繰り返しのスコープが確定したあとに一度だけ展開されます。既存の`$prototype`やincludeは従来のキーを保持します。組み込み構文への切り替えはキー移行になるため、適用済みのマニフェストを機械的に書き換えないでください。[接続例](../skills/codex/resonite-uix/references/recipes.md)を参照してください。

`observe '$member:KEY.FIELD' [...] --state STATE --json`は、明示した1〜64個のフィールドを読み取り専用で取得します。重複したセレクターは除かれ、同じComponentは1回の呼び出しにつき一度だけ読み取ります。戻り値には`count`、`components`、およびセレクターをキーとする`values`が含まれます。各値にはComponentのIDと型、既存のMemberValue（kind/id/type/value/targetId等）が保持されます。memberが欠落している場合は部分成功にせず失敗とします。再接続時に曖昧な候補を拒否する、通常のstable参照解決の挙動もそのまま維持されます。Componentをまたいだ読み取りはアトミックではなく、64件の上限はリストや入れ子になったmember内部のサイズを制限しません。

新規宣言は`resoloop manifest scaffold --output NEW_FILE.json --key KEY`で生成できます。`schema list`や`schema describe TOPIC --json`は、CLIの型定義に連動した部分仕様と最小例を返します。プロトタイプやincludeなどのソース展開と、実行時のComponentに対するReflectionは別です。カメラのpositionとtargetは3つの数値、schemaVersionは文字列`"1"`、camerasはブックマーク名をキーにしたオブジェクトです。[生成・識別診断・自動撮影](AUTHORING-ASSISTANCE.ja.md)も参照してください。

`resoloop`は複数のJSONソースを展開してから、schema v1として一括検証します。展開は接続なしで行われ、循環include、未解決のパラメーター、stableキーの衝突、既定の上限（10,000 JSONノード／10 MiB／64ソースファイル）への違反を変更操作の前に拒否します。JSONノード数にはフィールドや値も含まれ、Slot数ではありません。include先のファイルも同じ上限の対象に含まれます。大きな単一のownershipには、ルートで`"limits": { "expandedNodes": 20000 }`を指定できます（整数1〜250000）。バイト数とファイル数の上限は変わりません。コンパイル結果には、展開後のノード数、設定上限、バイト数が返されます。上限を増やしても、Resonite上での処理時間や実用的な動作速度は保証されません。

## Include、parameter、prototype、repeat

UIXの構造プロトタイプは`resoloop uix recipe list`、`describe NAME`、`export NAME --output NEW_FILE.json`で取得できます。通常のincludeと同じ上限、キー衝突検査、管理用stateを使い、新しいランタイム言語は追加しません。button、boolean-state、scroll-content、value-state、text-input、toggle、choice、sliderの接続口と、呼び出し側の見た目の構成は[レシピリファレンス](../skills/codex/resonite-uix/references/recipes.md)を参照してください。initやskills syncでもJSON資産を配布し、利用者による編集を保護します。

~~~json
{
  "include": ["materials.json"],
  "schemaVersion": "1",
  "ownership": { "key": "my-world" },
  "parameters": { "spacing": 1.5 },
  "variables": { "rootName": "ResoLoop_Test_MyWorld" },
  "prototypes": {
    "box": {
      "slot": { "key": "box-${i}", "name": "Box ${i}", "position": [0, 0, 0] },
      "components": []
    }
  },
  "slot": { "key": "root", "name": "${rootName}", "parent": "Root" },
  "children": [
    {
      "$prototype": "box",
      "$with": {},
      "$repeat": { "count": 4, "as": "i", "offset": ["${spacing}", 0, 0] }
    }
  ]
}
~~~

`${name}`が値全体の場合は数値、配列、オブジェクトの型を保ったまま置換し、文字列内に含まれる場合は文字列として埋め込みます。`$instance`は`$prototype`の別名です。`$with`はインスタンス固有の値、repeatの`as`は0始まりのインデックス、`offset`は各インスタンスのpositionに加算する3要素ベクトルです。展開後のSlotとComponentのキーは、宣言全体で一意でなければなりません。

includeは記述順に読み込まれ、`children`、`components`、`tests`を連結し、オブジェクトをマージします。後段のルートドキュメントがスカラー値を上書きします。includeのパスは、宣言元のJSONファイルからの相対パスです。

## Stable reference

- `$slot:key`: Slot ID
- `$component:key`: Component ID（旧`$ref:key`も互換性のため対応）
- `$member:key.Member`: Componentのmember ID
- `$slot-member:key.Rotation`: 宣言したSlotの公開フィールドID（Position / Rotation / Scale / Name / Tag / Parent / IsActive / IsPersistent / OrderOffset）
- `$asset:key`: インポート済みのアセットURLまたは宣言したURI

前方参照を利用できます。すべての参照が宣言されていること、さらにstrictモードではComponentやmemberが実行時のReflectionに存在することを確認してから、変更操作を開始します。クローズドジェネリックなComponent型も、文字列を変形せずそのままReflectionへ渡します。

Slotのフィールドには、Componentのフィールドと区別するため`$slot-member`を使います。例として、Reflectionで確認したSpinnerの`"_target": "$slot-member:crystal.Rotation"`があります。実際のフィールドIDは現在のSlotから取得し、同じワールドセッションであることを確認できない場合はstate内のSlotパスから再解決します。未知のSlotキーや公開フィールド名は、変更操作の前に拒否されます。駆動されるrotationは`managedFields`から外すか、固定配置Slotの子に分離し、再applyで動作が巻き戻らないようにします。これは参照値としての構文であり、Component用のset-memberプローブには使いません。Fluxマニフェストのバインディングは、現時点では従来のComponent member構文のみ対応します。

vector、quaternion、color/colorXなどの構造値は、JSON配列または`x/y/z/w`・`r/g/b/a`のオブジェクトを正規の入力形式とします。従来のカンマ区切り文字列も互換入力として受理され、ランタイムのオブジェクト表現と同じ値であれば2回目のapplyで差分は出ません。不正な要素数や数値は、変更操作の前に、対象の型と受理される例を添えて拒否されます。

Componentの`fields`はapplyのたびに宣言どおりの値へ揃えます。ランタイムが更新するカウンター、履歴、選択状態などを`initialFields`に置くと、新規作成時だけ初期化され、adoptや再applyでは上書きされません。ただし、リストmemberの宣言要素数が実機より少ないためにComponentを作り直すapply（planでは`recreate`）では、新しいComponentに`initialFields`を設定し直すため値が初期値に戻り、宣言していないmemberも型の既定値に戻ります。同型のComponentが複数あり再接続時の識別が必要な場合は、不変な管理値のmember名を`identityFields`に指定してください。`identityFields`に指定するmemberは`fields`または`initialFields`にも存在する必要があります。stateには型ごとの連番だけでなく、Slot内のインデックス、管理対象memberの集合、identity値も保存され、複数候補が残る場合は`STABLE_COMPONENT_AMBIGUOUS`で停止します。applyでComponentを削除または移動したあとは、同じSlotに残るキーのインデックスも実機の並びに合わせて保存し直します。中断した作り直し（`supersededId`が残るstate）や未確認のインデックス（`componentIndex: -1`）を指すstableセレクターは、同じワールドセッションで現在の保存IDを確認できる場合にのみ解決されます。セッションが変わった場合、現在のセッションが不明な場合、または保存IDが空もしくは消失した場合は、候補が1件であっても型や位置で補完せず`STABLE_COMPONENT_AMBIGUOUS`で停止します。stateはそのまま残し、所有関係と対応するComponentを確認したうえで復旧してください。

`initialFields`は書き込みを作成時のみに限定します。その場合でも、stableセレクターで宣言した参照はチェックポイントの照合条件になります。別のComponentが実行中に参照を駆動する場合は、駆動元の結線を宣言し、受け側の`fields`と`initialFields`からその参照を外してください。数値・文字列・選択状態などの初期値には引き続き`initialFields`を使えます。

CLIの`validate --strict`、`plan`、`apply`、`test`は、ownershipの作業ルートに`FrooxEngine.AI_GeneratedContent`を自動追加し、`Source`を実行中のresoloopの名前とバージョン（例: `[resoloop 0.1.0]`）に設定します。子Slotのうち`runtimeRelocatable: true`が指定されたルート、または`Grabbable`、`RawDataTool`、`AvatarRoot`、`ObjectRoot`を持つルートにも同じComponentを追加します。この自動追加されたComponentはplanとstateに含まれ、2回目のapplyでは書き込みません。入力JSON自体は書き換えません。低水準の`slot create`でも、そのコマンドで作ったSlot自体を生成オブジェクトのルートとして同様にタグ付けします。

## Transform管理とstable key migration

既存Slotの配置を宣言へ取り込むときは、resoloopが管理するトランスフォームの範囲を明示的に狭められます。

~~~json
{
  "slot": {
    "key": "panel-v2",
    "migrateFrom": "panel",
    "name": "Panel",
    "position": [0, 1, 2],
    "scale": [1, 1, 1],
    "managedFields": ["scale"]
  },
  "components": [{
    "key": "grabbable-v2",
    "migrateFrom": "grabbable",
    "type": "FrooxEngine.Grabbable"
  }]
}
~~~

`managedFields`に指定できるのは`position`、`rotation`、`scale`です。省略時は、宣言されたトランスフォームをすべて管理します。既存Slotで`preserveWorldTransform: true`を指定すると、これら3つのローカル値は更新されません。`preserveWorldTransform`と`managedFields`を併記した場合は保持が優先されます。Slot名はどちらの設定にも関係なく管理されます。stableキーを保ったまま親を変更する操作はplanで`relocate`となり、ResoniteLinkのParent更新によってSlot IDを維持します。`relocationTransform`には`local`（既定）または`world`を指定できます。`local`では、移動先の親のもとでも現在のローカル値または通常の管理対象フィールドを使います。ResoniteはParent更新時にワールドトランスフォームを保つため、`local`ではParentと同じ更新の中でposition/rotation/scaleを書き戻します（管理対象は宣言値、それ以外は移動前の値で、駆動中のフィールドも含みます）。`world`では、旧Slotと移動先の親についてRootからのトランスフォームチェーンを観測し、ワールド行列を維持するローカルのposition/rotation/scaleを再計算します。`world`を指定した既存のトランスフォームは以後管理対象外となり、2回目のapplyで宣言したローカル値には戻りません。新規Slotには、どちらのポリシーでも宣言値が初期値として適用されます。

装備などにより実行中だけ宣言親の外へ移動するアイテムのルートには、`runtimeRelocatable: true`を指定できます。その場合、同じSlot上に再接続後にSlotを特定するための管理Componentを最低1つ宣言してください。ワールドセッションが異なるか同一性を確認できない場合、resoloopはRoot以下を最大深さ64まで探索し、Slot名と管理Componentの型・member集合・`identityFields`が一意に一致した場合だけ再解決します。同じ条件に一致する候補が複数ある場合は、保存パス上に候補があっても停止します。Componentの追加が途中で止まった場合は、旧形式のチェックポイントも含め、作成を確認できていない追加予約はSlotの照合にも`--prune`の削除対象にも使いません（型を変える作り直しの予約はこの対象外です）。既存の管理ComponentでSlotを一意に確認できれば、同じapplyを再実行できます。識別用の管理Componentをまだ持たないSlot（作成の途中で止まったもの）は、保存パスで照合して作成を再開します。アイテムのルートSlotが保存パスになく、同じ名前のSlotがワールドの別の場所にある場合は、装備などで移動した可能性があるため作成せずに停止します。作成を確認できていない追加予約は、stableセレクターでも型や位置から解決せず`STABLE_COMPONENT_AMBIGUOUS`で停止します。IDを確認できなかったruntimeRelocatableなSlotの記録は、保存パスにSlotがあっても`--prune`で削除しません。識別条件が揃わない場合はstateを保持し、実機のSlotと管理Componentを確認してください。アイテムが宣言親の外にある間の`plan`や`apply`は変更操作の前に`APPLY_RUNTIME_RELOCATABLE_ACTIVE`で停止するため、装備中のアイテムを複製したり強制的に元へ戻したりしません。アイテムをドロップして宣言親へ戻してからapplyしてください。

SlotやComponentの明示的なキーを変更する場合は、新しいキー側に`migrateFrom`で旧キーを1つ指定できます。stateだけを移行するため、対応するワールド内のオブジェクトを削除・再作成することはありません。旧キーと新キーの両方がstateに存在する場合、旧キーを同じ宣言内に残した場合、または同じ移行元を複数箇所で指定した場合は、曖昧な移行として検証またはplanで拒否されます。移行を適用してチェックポイントに保存されたあとは、`migrateFrom`を削除できます。

## Asset

~~~json
{
  "assets": {
    "albedo": { "kind": "texture", "source": "assets/albedo.png" },
    "mesh": { "kind": "mesh", "source": "assets/mesh.resonitelink.json" },
    "material": { "kind": "material", "source": "resdb:///..." }
  }
}
~~~

ローカルの`texture`、`audio`、およびResoniteLinkの`ImportMeshJSON`には公開インポートAPIを使います。ソースのハッシュと返されたURLをownershipのstateにチェックポイント保存し、内容が変わった場合だけ再インポートします。`resdb:`などの絶対URIはそのまま参照できます。マテリアルはワールド内のComponentとして宣言するか、既存のアセットURIを使います。

Blenderからは、`resoloop blender export FILE.blend --output NEW_DIRECTORY --name NAME --parent VERIFIED_PARENT`でメッシュ、画像、マテリアル接続を含むapplyバンドルを生成できます。均一な静的メッシュJSONは、アダプターで公式のバイナリAPIへ変換して送信し、UVチャンネルを保持します。画像パスは、既定ではResoniteホストから読み取れる必要があります。別ホストやコンテナ環境では、`--texture-transfer data`でピクセルデータを送信できます（[テクスチャの転送方式](TEXTURE-TRANSFER.ja.md)）。詳しくは[Blender制作](BLENDER.ja.md)を参照してください。

## Camera、scene artifact、test

~~~json
{
  "cameras": {
    "main": {
      "position": [0, 3, -8], "target": [0, 1, 0], "fieldOfView": 60,
      "width": 1280, "height": 720, "representative": true
    }
  },
  "tests": [{
    "name": "toggle wiring",
    "assertions": [
      { "target": "$component:toggle.TargetValue", "expected": "$member:renderer.Enabled" },
      { "target": "$component:renderer.Enabled", "expected": false, "phase": "after" }
    ],
    "probe": { "target": "$component:worker", "method": "Run", "arguments": { "count": 1 }, "safe": true },
    "timeoutMs": 2000, "pollMs": 100
  }]
}
~~~

~~~powershell
resoloop scene summary content/main.json --output artifacts/scene.json --json
resoloop capture content/main.json --camera main --output artifacts/main.svg --json
resoloop capture content/main.json --camera main --output artifacts/main.jpg --json
resoloop test content/main.json --json
resoloop test content/main.json --probe --yes --json
~~~

`capture`の`.jpg`および`.png`出力では、明示したカメラのワールド座標、注視点、縦画角から専用のInteractiveCameraを作成し、公開のCaptureメソッドで撮影します。Resonite本体と同じPictures/Resonite（既存のOneDriveリダイレクト先も自動検出）から完成した新規画像を読み取り、`screenshotAvailable: true`を返します。別の保存先は`--screenshots-dir DIR`、待ち時間は`--capture-timeout 60`で指定できます。元の写真はそのまま残し、専用のSlotはfinally処理で削除します。マニフェストは自動applyされません。撮影中は他の写真撮影を避けてください。PNGがゲーム側でJPEGに変換される場合は、`.jpg`を指定するかKeep Original Screenshot Formatを有効にしてください。詳細はREADMEのIn-game screenshotsを参照してください。

`.svg`出力は従来の再現性のあるオフライン投影であり、`screenshotAvailable: false`を返します。CIではSVGとシーンJSONを比較できます。`scene summary`および撮影時のシーンJSONは、宣言上のワールド境界（world bounds）、配置、マテリアル欠落、無効な参照を報告します。

通常の`test`はFieldとReferenceの構造だけを検証します。プローブの実行には、マニフェストでの`safe: true`とCLIでの`--probe --yes`の両方が必要です。公開Reflectionにメソッドが存在しない場合は呼び出さず、`structuralOnly: true`と未評価の`phase: "after"`検証項目を明示します。メソッドが利用可能であれば公開SyncMethod APIで呼び出し、タイムアウトまで`phase: "after"`の条件が満たされるかを繰り返し確認します。

公開メソッドを使わず、フィールドの一時的な状態だけを検証する場合は、元の値へ自動で戻すプローブ（`set-member`）を使えます。

~~~json
{
  "probe": {
    "kind": "set-member",
    "target": "$component:button.Enabled",
    "value": false,
    "restore": true,
    "safe": true
  }
}
~~~

`set-member`はフィールドだけを対象とします。一時的に値を変更している間、`phase: "after"`の条件が満たされるかを繰り返し確認し、成功・失敗・キャンセルのいずれであっても元の値を復元して再読み取りで確認します。`restore: false`は拒否されます。従来のメソッドプローブは、`kind`を省略した場合の既定値です。

幅と長文のように複数の条件をまとめて試す場合は、`set-members`を使います。

```json
{
  "probe": {
    "kind": "set-members", "safe": true, "restore": true,
    "values": {
      "$member:canvas.Size": [320, 240],
      "$member:label.Content": "A longer paragraph for the narrow layout."
    }
  },
  "assertions": [{ "target": "$member:canvas.Size", "expected": [320, 240], "phase": "after" }]
}
```

`values`には1〜32個のComponentフィールドを指定でき、すべての対象について存在、型変換、重複を事前に検証します。元の値を退避したあとに順番に書き込み、失敗時やキャンセル時も書き込みを試みたフィールドを逆順に復元して再読み取りします。1つの復元が失敗しても残りの復元は中断せず、復元できなかったセレクターを`PROBE_RESTORE_FAILED`の`targets`に返します。これはアトミックなトランザクションではないため、他ユーザーが同時に編集するフィールドでは実行しないでください。実行には通常と同じ`test --probe --yes`が必要です。これはフィールド値の検証であり、文字の折り返し、スクロール末尾、実際のクリック動作は、別途captureや実操作で確認します。[UIXサンプル](../examples/uix-responsive.json)を参照してください。

アサーションではmemberの値に加え、`$component:key`の存在や`kind: "child-count"`を扱えます。child-countでは、`name`、`componentType`、固定の`count`、またはプローブ実行前からの`delta`を指定できます。`assertions`が欠落している場合は`APPLY_TEST_ASSERTIONS_MISSING`になります。未知のプロパティは黙って無視せず、たとえば`argumnts`に対して`arguments`を候補として提示します。

## Diff、rename、prune、recovery

~~~powershell
resoloop diff content/main.json --json
resoloop diff content/main.json --changes-only --json
resoloop diff content/main.json --deletes-only --json
resoloop apply content/main.json --prune --yes --json
~~~

`diff`はcreate/update/rename/recreate/delete/no-opの種別、その理由、およびリスト要素のadded/removedを返し、ワールドは変更しません。JSONの`changes`には常にno-op以外の変更が入り、`--changes-only`、`--creates-only`、`--deletes-only`、`--summary`は`operations`の表示だけを絞り込みます。SyncObjectのリストは、子memberを構造値へ正規化してから比較します。renameはstableキーで同一のSlotを追跡して名前を更新します。削除候補となるのは、stateに記録されたownershipルート内の対象だけです。ワールドの再読み込み後にapplyが照合した、宣言から外れた古い（staleな）SlotやComponentのIDは、そのapplyのチェックポイントでstateに保存されます（planとdiffはstateを書き込みません）。そのため、同じセッション内で続けて実行する`--deletes-only`や`--prune`でも対象から外れません。通常のapplyでは削除を行いません。`--prune --yes`では、不要になった親Slotがある場合、配下のSlotやComponentを個別に削除せず、最上位の不要な親Slotを1回削除して対応するstateをまとめてチェックポイント保存します。親に含まれない不要なComponentだけは個別に削除します。

ResoniteLinkの操作はトランザクションではありません。失敗時のコンテキストには`atomic: false`とチェックポイントのパスが含まれます。途中で失敗したあとは、エラーに含まれる`recovery`と`suggestions`を確認してください。`APPLY_LIST_SHRINK_NOT_CONVERGED`では、原因を変えずに再実行すると再び失敗する場合と、中断した置換を取り消したあとに同じ宣言で再実行すれば宣言どおりの状態へ揃う場合があります。

チェックポイントのschema 2は、Slotの正確な名前セグメントを保存します。`resoloop slot inspect 'path:["Root","A/B"," Label "]' --json`のように指定すると、名前内の区切り文字や前後の空白を保持できます。通常のスラッシュ区切りのパスは階層の区切りとして解釈されます。schema 1のstateも読み込み可能で次の保存時に移行されますが、失われた曖昧な名前情報は復元されません。宣言のschemaVersionは`"1"`のままです。同名の兄弟Slotは、キーが異なっていても検証で拒否されます。Componentのpruneや移動に伴う削除、作り直しに伴う旧Componentの削除、`APPLY_LIST_SHRINK_NOT_CONVERGED`の取り消しに伴う削除を始める前に、同じSlotの保存インデックスを未確認値（`componentIndex: -1`）としてチェックポイント保存します。削除後のSlotの再読み込みに失敗しても、同じセッションで保存IDが残るComponentのインデックスは修復できます（pruneの削除応答を失った場合は`--prune --yes`で再実行します）。IDが失われた移動中のキーなどは位置から推測せず停止します。修復前にワールドを再読み込みした場合も変更前に`STABLE_COMPONENT_AMBIGUOUS`で停止するため、stateと実機の対応を確認してください。

生成コンテンツのチェックポイントには、`worldSessionId`と診断用の接続ID`sessionId`が含まれます。schema 1および2のうち、`worldSessionId`が欠落しているか`null`になっているチェックポイントも読み込めます。新旧ともに空でない`worldSessionId`が一致する場合に、現在のSlotやComponentに対して保存IDを照合します。IDが異なる場合や同一性を確認できない場合は、保存パス、型、管理member、identity値、参照先など、保存されている照合情報を使います。同じワールドと確認できない状態から空でない`worldSessionId`を保存する際は、再確認できなかった生のIDを空にし、照合情報だけを残します。現在のワールドセッションIDを取得できない場合は`null`を保存します。UDPが利用できなくても、照合情報で対象を確認できる通常の操作は続けられます。[セッション探索](DISCOVERY.ja.md)を参照してください。

同じ表示名であっても、新しいキーは新しい役割として作成され、旧役割のprune対象とは別のIDになります。現行のキー（live）と宣言から外れた古いキー（stale）が同じSlotを所有している場合は、変更前に`APPLY_SLOT_OWNERSHIP_CONFLICT`で停止します。ComponentやSlotのライフサイクル変更後は、シンボリック参照を読み戻して1回修復を試み、それでも保持されない場合は`APPLY_REFERENCE_NOT_RETAINED`を返します。旧ドライバーが対象を占有している場合は、明示的なpruneを含めた計画を確認してください。pruneが自動で有効になることはありません。

同じマニフェスト内に、Reflectionで確認できる駆動元と受け側のstableセレクターがある場合、`validate --strict`およびdiff・applyの事前検証は書き込み前に停止します。外側のエラーコードは`APPLY_VALIDATION_FAILED`、詳細コードは`APPLY_DRIVEN_REFERENCE_CONFLICT`です。既定のテキスト出力には、競合ごとに駆動元の宣言位置とキー／member、受け側の宣言位置とキー／memberが表示されます。JSON出力では、`error.context.issues[]`の`code`、`path`、`message`で詳細を確認できます。対象は確認済みの`DriveRef<AssetRef<T>>`です。通常の`validate`はオフラインで宣言の形式と参照の構文を検査します。

保存済みの参照を使ってComponentを探し直すときは、現行の展開済み宣言の`fields`または`initialFields`にstableセレクターが残っているmemberを照合に使います。そのmemberの参照先を変更する場合も、前回のチェックポイントに記録された参照先で元のComponentを特定してから更新します。条件を外したあと、同型のComponentが残る状態で参照先が未解決であるか、候補が1件に絞れない場合は、位置による推測を行わず変更前に`STABLE_COMPONENT_AMBIGUOUS`で停止します。宣言から消えたキーをpruneする場合は、そのキーに記録されていた参照条件を使います。再照合で、型・member・identityが一致する保存IDのComponentが同じSlotに残っていても、保存参照を照合した結果として候補が0件になる場合は`STABLE_COMPONENT_AMBIGUOUS`（`saved-reference-mismatch`）で停止します。受け側の宣言から駆動される参照を外したら、diffで既存のComponentを再利用できることを確認してからapplyしてください。`observe`とFluxバインディングはチェックポイントの情報だけで解決するため、applyで更新済みのチェックポイントを使ってください。

同じワールドセッションで保存IDのComponentが消失し、そのSlotに別の同型Componentが残っている場合、planとapplyは変更前に`STABLE_COMPONENT_AMBIGUOUS`（`reason: saved-id-not-found`）で停止します。ワールドセッションの同一性が不明で、観測したSlotのIDが変わっていない場合も同じです。型・member・位置が一致しても、別のComponentを自動で引き継ぐことはありません。stateを保持したまま対応関係を確認してください。管理対象を意図的に削除したと確認できた場合は、stateをバックアップしたうえで、削除済みComponentのキーだけをstateから外して再applyすると、新しい管理Componentが作成されます。ワールドの再読み込みでセッションが変わった場合は、従来どおり保存された照合情報を使います。

ResoniteLinkはリストの要素を削除できません（短いリストを送っても先頭の要素が置き換わるだけです）。そのため、`fields`直下に宣言したリストmemberの要素数が実機より少ない既存Componentは、planで`recreate`となります。Componentの型もその場では変更できないため、宣言の`type`がstateに保存された型と異なるキーも`recreate`となり、新しい型で作り直します。syncObject内などの入れ子のリストはこの作り直しの対象外であり、要素数を少なく宣言しても宣言どおりの要素数になるとは限りません。applyでは同じSlotに新しいComponentを作って宣言したフィールドを書き込み、リストを読み直して確認してから、管理Componentの参照を張り替え、旧Componentを削除します。Componentの移動と同じく、この削除に`--prune`は不要です。新しいComponentでは、`initialFields`は宣言の初期値に、宣言していないmemberは型の既定値に戻ります。stateに記録のないComponent（adoptの初回のapplyで取り込むもの）は作り直さず、その場で更新します。保存IDで確認できないComponent（作成が中断したキーに型と位置で照合したもの）も作り直さず、`STABLE_COMPONENT_AMBIGUOUS`で停止します。また、次の場合も停止します。

- `APPLY_LIST_SHRINK_REFERENCED`（変更前）: 管理Componentが同じ位置に参照を宣言していない対象（syncObjectの一部だけを宣言した場合の、宣言していない子も含みます）から、旧Componentやそのmemberが参照されています。検査対象はapplyが読み取った階層（`slot.parent`以下でapplyが読み取る深さまで）のみであり、その範囲外からの参照は旧Componentの削除によって切れます。参照元を`$component:`などで管理対象として宣言するか、参照を外してください。
- `APPLY_LIST_SHRINK_NOT_CONVERGED`（検証時）: 新しいComponentでもリストが宣言より長いまま残りました。相互参照などで書き込みを保留したリストも、旧Componentを削除する前に読み戻して確認します。旧Componentが残っており、かつ参照を切らずに削除できる置換だけを取り消してstateを戻します。今回のapplyで作った置換だけでなく、前回のapplyで作った再開中の置換も、安全に取り消せる場合は取り消しの対象です。すでに参照されている置換や、旧Componentが消えていて戻せない置換は削除せず、コンテキストの`inProgress`とチェックポイントに残します。ランタイムがリストを補充した場合は、宣言する要素数や補充の原因を修正してから再実行してください。参照のない中断中の置換について宣言をさらに短くした場合は、取り消し後に同じ宣言で再実行すると旧Componentから作り直せます。エラーに含まれる`recovery`と`suggestions`に従ってください。
- `APPLY_RECREATE_INTERRUPTED`（変更前）: 作り直しが途中で止まり、自動では再開できません。`reason`が`session-changed`の場合は、ワールドの再読み込みや探索結果の欠落などにより、同じワールドセッションだと確認できていません。エラーのsuggestionsと`stateFile`に従ってください（stateの編集が必要です）。候補には管理外の同型Componentも含まれるため、旧Componentと新Componentの組とは限りません。参照の有無、リスト、位置は観測情報にすぎず、所有の証明にはなりません。中断した作り直しのComponentだと確認できた候補の現在のIDだけを`resoloop component remove ID --yes`で削除し、確認できない場合は候補をそのまま残してstateを維持し、削除や推測による編集を行わないでください。手作業で候補を削除すると同じSlot内の後続Componentが前へ詰まるため、`candidates`の`position`と`slotKeys`を使ってstateの`componentIndex`を修正してから再実行してください。同じSlotに同じ型のキーがほかにもある場合は自動で区別できないため、stateをそのまま残し、各候補の参照先を確認してください。`key-not-declared`の場合は、同じセッションのうちにキーを元のSlotへ戻して再実行すると完了します。キーが不要であれば、完了後にキーを外して`--prune`で削除してください。`declaration-shrank`の場合は、新しいComponentが持つ要素数以上を宣言して同じセッションで再実行し、作り直しを終えてから宣言を短くしてください。`replacement-unverified`の場合は、`candidates`のうちリストが宣言と一致するものが、中断したapplyで作られた新しいComponentである可能性が高い候補です。同じapplyで後から作られるComponentを宣言が参照している場合は初期値なしで作成されるため、リストがすべて空の候補もその可能性があります。ただし、利用者が配置したリストが空のComponentとは見分けられません。`resoloop component inspect ID`で確認し、中断したapplyが作ったと確認できたものだけを`resoloop component remove ID --yes`で削除して再実行してください。当てはまる候補がない場合は、エラーのsuggestionsに従ってください（stateの編集が必要です）。

同じチェックポイントへのapplyは書き込みロックで直列化され、競合が発生した場合はワールドを変更する前に`APPLY_STATE_BUSY`で停止します。読み取り側は、置き換え可能な完全なスナップショットを読み取ります。ロックファイルの存在だけでは実行中と判断せず、使用中のロックを削除して迂回しないでください。これは、別のstateが同じワールド内のオブジェクトへ書き込む競合を防いだり、観測中のワールド全体の一貫性を保証したりする仕組みではありません。

## Flux module manifest

[examples/flux/resoloop.flux.json](../examples/flux/resoloop.flux.json)を参照してください。モジュールごとにソース、Fluxモジュールパス、`dependsOn`を宣言します。循環依存は事前に拒否され、依存関係の順でビルドに成功したものだけをデプロイします。

~~~powershell
resoloop flux validate-manifest examples/flux/resoloop.flux.json --json
resoloop flux deploy-manifest examples/flux/resoloop.flux.json --json
resoloop flux watch examples/flux/resoloop.flux.json --json
~~~

`validate-manifest`はライブ接続前に、マニフェストJSON、ソース、依存関係、モジュールのシグネチャ、バインディングの網羅性を検証します。parentに`$slot:key`を使う場合は、`worldState`または`--state`が必要です。CLIで明示した`--state`はカレントディレクトリ基準、マニフェスト内の`worldState`、`source`、`deployState`はマニフェスト基準のパスとして解釈されます。同じワールドセッションであれば保存IDを検証し、異なる場合や同一性が不明な場合は保存パスと照合情報から再解決します。parentとバインディングでワールドセッションの確認結果を共有します。モジュールの入出力は、次のようにstableバインディングとして宣言できます。

~~~json
{
  "name": "controller",
  "source": "Controller.pg",
  "module": "Controller",
  "bindings": {
    "TargetSlot": { "target": "$slot:root", "mode": "source" },
    "Enabled": { "target": "$member:renderer.Enabled", "mode": "drive" }
  }
}
~~~

`source`はFluxモジュールの`in`名、`drive`は`out`名をキーにします。sourceの対象はSlot、Component、memberのいずれかで、driveの対象はmemberのみです。resoloopはワールドstateから現在のIDを再解決し、Flux-SDKのInputMapとOutputMapへ渡します。バインディング宣言と解決結果が一致しない場合はデプロイしません。デプロイstateには、ソース、バインディング、間接依存を含む依存関係のハッシュと、置換後のモジュール子Slot IDが保存され、no-op/updateと非アトミックなリカバリを報告します。結果の`parentSlotId`はデプロイ先、各モジュールの`moduleSlotIdBefore`と`moduleSlotIdAfter`はデプロイ前後にparent直下を再観測して得たモジュール子SlotのIDです。ハッシュにはセッション単位の対象IDを含めず、IDはデプロイstateに別枠で保存します。

ソースと依存関係のハッシュが一致するバインディング付きモジュールは、IDが同じ場合も含め、モジュール直下を深さ1で読み取り、**各バインディング名・方向・現在の対象**の接続を確認してからno-opと判定します。具体的には、Flux-SDK 1.9.0の`Input:`、`Input:[Elem]`、`Input:[Global]`の名前付きSlotにある入力参照（通常入力ではSourceからの接続も含む）と、`Output:` SlotのDriveおよびNodeの接続を照合します。すべての対象IDがモジュール内のどこかに現れるだけでは不十分です。同名Slotの重複、接続切れ、取得できない情報、未対応の構造がある場合はno-opにせず再デプロイします。これにより、接続先の入れ替えや同一IDのままの配線変更を修復しつつ、保存・再読み込み後も正しく配線されたモジュールを置き換えずに`store`/`sync`の状態を保持できます。プログラムAPIで検証コールバックを省略した場合も、バインディング付きモジュールは再デプロイされます。watchは変更を検出すると、ビルドに成功したものだけを検証済みのparentへ再デプロイします。

0.2.0のバインディング付きデプロイstateはハッシュが変わるため、一度再デプロイして新形式へ更新してください。追加された`targets`を含むstateは0.2.0では読み込めません。再デプロイするとモジュール内の実行時の状態が初期化されるため、旧stateからの移行や一致を検証できない構造の再デプロイを行う前に、必要な値を退避してください。

マニフェストのデプロイでは、ソースヘッダーの`in`/`out`シグネチャとバインディングを一対一で照合してからビルドとデプロイへ進み、方向、ワールド内の対象型、driveの対象がmemberであるかを検査します。`int`/`int32`/`System.Int32`や`bool`/`System.Boolean`などのスカラー型の別名は同値として扱われます。ビルド結果の`Packing 0 ProtoFlux nodes`は`FLUX_EMPTY_MODULE`、未結線のポートは`FLUX_MODULE_PORT_UNBOUND`になります。Flux-SDK 1.11では、モジュール子Slotが宣言名に`.pg`を付けた名前でparent直下に作られ、同名の子を置き換えます。そのため、同じ名前になるモジュール（同じモジュールの複数エントリなど）は`FLUX_MODULE_CHILD_COLLISION`として拒否されます。複数のインスタンスは1つのモジュールでまとめて扱うか、parentの異なるマニフェストに分けてください。Flux-SDK 1.9.xの`IButton global`のようなインターフェースglobalは、既知の非アトミックな失敗を避けるためデプロイ前に拒否されます。具象Componentの`element`入力からモジュール内で`asDrivenGlobal`を使うか、イベントだけであればDynamic Impulseブリッジを選んでください。

弾や標的のような同型のインスタンスを多数使う場合は、各テンプレートに完全なコントローラーグラフを複製せず、テンプレート側のFluxはDriverなどの必要最小限の処理だけに限定します。インスタンスの状態は型を統一した名前空間付きのDynamicVariableに保存し、上限付きのオブジェクトプールの確保・更新・衝突処理・リセット・再利用を1つのコントローラーモジュールへ集約します。プール枯渇時の挙動を定義し、再利用前にすべての状態をリセットしてください。

## Portable item audit

~~~powershell
resoloop item audit Root/MyItem --strict --json
~~~

RawDataToolとして使うアイテムには、ポータブル監査に加えて、装備前に次を実行します。

~~~powershell
resoloop tool audit '$slot:tool-root' --state .resoloop/state/tool.json --depth 16 --json
~~~

`tool audit`は、RawDataTool.TipReferenceがアイテムのルート内を指していること、左右のGripPoseReference.HandSideが存在すること、各GripPoseのローカルZ+が先端（tip）方向を向いていること（既定では内積0.8以上）を検査します。これはジオメトリの構造検査であるため、成功してもPrimary actionや実際の装備感は`structuralOnly: true`のままです。

Grabbableを保存する前に、ルート以下のSlot・Component・入れ子のmemberを内部の参照対象として検査します。ルート外への通常参照とFlux参照は保存後に切れるエラー、Userなど再取得を前提とする参照はruntime-context警告、`--allow-external`で指定したIDまたはstableセレクターは明示許可として分類されます。strictモードでは警告も不合格になります。Grabbable、Fluxモジュール、実行時の参照対象を同じ保存ルートへ収めてから監査してください。

エンジン既定のシェーダー・フォント・マテリアルのようにセッションごとに対象IDが変わる外部参照を意図して許可する場合は、まず通常の監査結果でComponent型とmemberパスを確認し、`--allow-external-role PBS_Metallic:_shader`、`--allow-external-role TextRenderer:Font`、`--allow-external-role 'TextRenderer:Materials[0]'`のように正確なロールを指定します。ロールによる許可は、対象がエンジン既定であることを自動で推測する仕組みではありません。そのmemberが外部参照であっても問題ないと確認した結果を、安定して宣言するためのものです。広い型単位では許可せず、監査結果に現れたmemberパスだけを使ってください。

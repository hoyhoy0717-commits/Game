#==============================================================================
# ■ [몬스터 시스템 00] 설정 (MonConfig)
#------------------------------------------------------------------------------
#  RPG Maker XP (RGSS1) 용 몬스터 수집 RPG 시스템.
#  스크립트 에디터에서 "Main" 위에 00 → 07 순서대로 붙여넣으세요.
#  (또는 dist/MonsterSystem.rb 하나만 붙여넣어도 됩니다.)
#==============================================================================

module MonConfig
  #--------------------------------------------------------------------------
  # 기본
  #--------------------------------------------------------------------------
  MAX_PARTY = 6          # 지닐 수 있는 최대 마리 수 (넘치면 박스로)
  MAX_LEVEL = 100

  #--------------------------------------------------------------------------
  # 야생 조우
  #   데이터베이스 > 타일셋에서 풀숲 타일의 "지형 태그"를 아래 번호로 지정.
  #   ENCOUNTERS 에 맵 ID 별 출현 표를 적습니다.
  #   [종족, 최소Lv, 최대Lv, 출현가중치]
  #--------------------------------------------------------------------------
  GRASS_TERRAIN_TAG = 1
  ENCOUNTER_RATE    = 10   # 풀숲 한 걸음당 1/10 확률
  ENCOUNTERS = {
    # 맵ID => 출현표
    1 => [[:JJIKJWI, 2, 4, 40], [:SAEBYEOK, 2, 4, 40], [:JJIRIBEOL, 3, 5, 20]],
    2 => [[:JJIKJWI, 4, 7, 30], [:DOLMENGI, 5, 7, 30], [:GEURIMJA, 5, 8, 25],
          [:JJIRIBEOL, 5, 7, 15]],
  }

  #--------------------------------------------------------------------------
  # 아이템 연동 (데이터베이스 > 아이템 의 ID)
  #   포획구와 회복약을 데이터베이스에 만든 뒤 ID 를 적어 주세요.
  #   상점 이벤트로 그대로 팔 수 있습니다.
  #--------------------------------------------------------------------------
  BALL_ITEMS = { 33 => 1.0, 34 => 1.5, 35 => 255.0 }  # 아이템ID => 포획 보정
  HEAL_ITEMS = { 1 => 30, 2 => 100 }                   # 아이템ID => HP 회복량

  #--------------------------------------------------------------------------
  # 이벤트 연동 변수
  #--------------------------------------------------------------------------
  RESULT_VARIABLE  = 1   # 전투 결과: 1=승리 2=패배 3=도주 4=포획
  STARTER_VARIABLE = 2   # 고른 스타팅 번호(1~3) — 라이벌 분기에 사용

  #--------------------------------------------------------------------------
  # 전멸 시 (nil 이면 게임 오버 화면)
  #   [맵ID, x, y] — 보통 마지막 회복 장소(센터)
  #--------------------------------------------------------------------------
  WHITEOUT_POINT = [1, 10, 10]

  #--------------------------------------------------------------------------
  # 스타팅 몬스터
  #--------------------------------------------------------------------------
  STARTERS      = [:HWAROONG, :MULKKOMI, :SSAKDOL]
  STARTER_LEVEL = 5

  #--------------------------------------------------------------------------
  # 맵에서 누르는 단축키 (Input::X = A키, Y = S키, Z = D키)
  #--------------------------------------------------------------------------
  PARTY_KEY = Input::Z    # 파티 화면
  DEX_KEY   = Input::Y    # 도감 화면

  #--------------------------------------------------------------------------
  # 효과음 / ME (Audio/SE, Audio/ME 의 파일명. "" 이면 재생 안 함)
  #--------------------------------------------------------------------------
  HIT_SE     = "042-Knock03"
  LEVELUP_ME = "007-Fanfare01"
  EVOLVE_ME  = "010-Item01"
  CATCH_ME   = "001-Victory01"

  def self.play_se(name)
    return if name == nil or name == ""
    begin
      $game_system.se_play(RPG::AudioFile.new(name, 80, 100))
    rescue StandardError
    end
  end

  def self.play_me(name)
    return if name == nil or name == ""
    begin
      $game_system.me_play(RPG::AudioFile.new(name, 100, 100))
    rescue StandardError
    end
  end

  #--------------------------------------------------------------------------
  # 글꼴 — 한글이 □ 로 나오면 true 로 바꾸고 설치된 글꼴명을 적으세요.
  #--------------------------------------------------------------------------
  SET_FONT   = false
  FONT_NAMES = ["나눔고딕", "맑은 고딕", "굴림", "Arial"]
  FONT_SIZE  = 20
end

if MonConfig::SET_FONT
  Font.default_name = MonConfig::FONT_NAMES
  Font.default_size = MonConfig::FONT_SIZE
end
#==============================================================================
# ■ [몬스터 시스템 01] 데이터 (MonData)
#------------------------------------------------------------------------------
#  타입 / 상성 / 기술 / 종족 데이터. 전부 오리지널 몬스터입니다.
#  새 몬스터·기술은 여기에 추가하면 됩니다.
#==============================================================================

module MonData
  #--------------------------------------------------------------------------
  # 타입
  #--------------------------------------------------------------------------
  NORMAL, FIRE, WATER, GRASS, ELECTRIC, GROUND, FLYING, DARK = 0, 1, 2, 3, 4, 5, 6, 7
  TYPE_NAMES  = ["노말", "불", "물", "풀", "전기", "땅", "비행", "어둠"]
  TYPE_COLORS = [[168, 168, 120], [240, 112, 48], [96, 144, 240], [112, 200, 80],
                 [248, 208, 48], [200, 168, 96], [152, 144, 240], [96, 72, 88]]

  # 상성표: [공격 타입][방어 타입] 중 1배가 아닌 것만
  TYPE_CHART = {
    NORMAL   => { DARK => 0.5 },
    FIRE     => { GRASS => 2.0, WATER => 0.5, FIRE => 0.5, GROUND => 0.5 },
    WATER    => { FIRE => 2.0, GROUND => 2.0, WATER => 0.5, GRASS => 0.5 },
    GRASS    => { WATER => 2.0, GROUND => 2.0, FIRE => 0.5, GRASS => 0.5, FLYING => 0.5 },
    ELECTRIC => { WATER => 2.0, FLYING => 2.0, GRASS => 0.5, ELECTRIC => 0.5, GROUND => 0.0 },
    GROUND   => { FIRE => 2.0, ELECTRIC => 2.0, GRASS => 0.5, FLYING => 0.0 },
    FLYING   => { GRASS => 2.0, ELECTRIC => 0.5, GROUND => 0.5 },
    DARK     => { NORMAL => 2.0, DARK => 0.5 },
  }

  #--------------------------------------------------------------------------
  # 기술
  #   :이름, :type, :power(0=변화기), :acc(명중), :pp, :effect
  #   effect: :atk_down :def_down (상대) / :atk_up :def_up (자신) / :priority
  #--------------------------------------------------------------------------
  MOVES = {
    :HEADBUTT   => { :name => "들이받기",     :type => NORMAL,   :power => 40, :acc => 100, :pp => 35 },
    :CLAW       => { :name => "발톱긁기",     :type => NORMAL,   :power => 40, :acc => 100, :pp => 35 },
    :SNARL      => { :name => "으르렁",       :type => NORMAL,   :power => 0,  :acc => 100, :pp => 40, :effect => :atk_down },
    :GLARE      => { :name => "노려보기",     :type => NORMAL,   :power => 0,  :acc => 100, :pp => 30, :effect => :def_down },
    :DASH       => { :name => "날쌘돌격",     :type => NORMAL,   :power => 40, :acc => 100, :pp => 30, :effect => :priority },
    :CRUSH      => { :name => "짓누르기",     :type => NORMAL,   :power => 85, :acc => 100, :pp => 15 },
    :HARDEN     => { :name => "껍질굳히기",   :type => NORMAL,   :power => 0,  :acc => 100, :pp => 30, :effect => :def_up },
    :FOCUS      => { :name => "투지",         :type => NORMAL,   :power => 0,  :acc => 100, :pp => 20, :effect => :atk_up },
    :SPARK_SPIT => { :name => "불씨뱉기",     :type => FIRE,     :power => 40, :acc => 100, :pp => 25 },
    :FLAME_FANG => { :name => "화염송곳니",   :type => FIRE,     :power => 65, :acc => 95,  :pp => 15 },
    :INFERNO    => { :name => "업화포",       :type => FIRE,     :power => 90, :acc => 100, :pp => 15 },
    :DROPLET    => { :name => "물방울탄",     :type => WATER,    :power => 40, :acc => 100, :pp => 30 },
    :STREAM     => { :name => "물줄기",       :type => WATER,    :power => 65, :acc => 100, :pp => 20 },
    :TIDAL      => { :name => "해일",         :type => WATER,    :power => 90, :acc => 100, :pp => 15 },
    :VINE_LASH  => { :name => "넝쿨후리기",   :type => GRASS,    :power => 45, :acc => 100, :pp => 25 },
    :LEAF_BLADE => { :name => "잎새칼날",     :type => GRASS,    :power => 60, :acc => 95,  :pp => 25 },
    :FOREST     => { :name => "숲의분노",     :type => GRASS,    :power => 90, :acc => 100, :pp => 10 },
    :ZAP        => { :name => "찌릿침",       :type => ELECTRIC, :power => 40, :acc => 100, :pp => 30 },
    :THUNDER    => { :name => "뇌격",         :type => ELECTRIC, :power => 90, :acc => 100, :pp => 15 },
    :MUD        => { :name => "진흙던지기",   :type => GROUND,   :power => 45, :acc => 100, :pp => 25 },
    :QUAKE      => { :name => "대지강타",     :type => GROUND,   :power => 90, :acc => 100, :pp => 10 },
    :PECK       => { :name => "부리찌르기",   :type => FLYING,   :power => 35, :acc => 100, :pp => 35 },
    :GALE       => { :name => "칼날바람",     :type => FLYING,   :power => 60, :acc => 100, :pp => 20 },
    :BITE       => { :name => "송곳니",       :type => DARK,     :power => 60, :acc => 100, :pp => 25 },
    :DARK_WAVE  => { :name => "흑염파",       :type => DARK,     :power => 85, :acc => 100, :pp => 15 },
    :STRUGGLE   => { :name => "발버둥",       :type => -1,       :power => 50, :acc => 100, :pp => 1 },
  }

  #--------------------------------------------------------------------------
  # 종족
  #   :base => [HP, 공격, 방어, 스피드]
  #   :catch => 포획률(3~255), :exp => 기초 경험치
  #   :evo => [진화 레벨, 진화 후 종족]
  #   :moves => [[배우는 레벨, 기술], ...]
  #   :graphic => Graphics/Battlers 의 파일명 (없으면 자동 도형으로 표시)
  #--------------------------------------------------------------------------
  SPECIES = {
    :HWAROONG => { :name => "화룡이", :types => [FIRE], :base => [39, 52, 43, 65],
      :catch => 45, :exp => 62, :evo => [16, :HWARYONG],
      :moves => [[1, :CLAW], [1, :SNARL], [6, :SPARK_SPIT], [10, :DASH], [14, :FLAME_FANG], [22, :FOCUS], [28, :INFERNO]],
      :desc => "꼬리 끝에 작은 불씨를 달고 다니는 아기 용. 기분이 좋으면 불씨가 커진다." },
    :HWARYONG => { :name => "화염룡", :types => [FIRE, DARK], :base => [62, 78, 60, 84],
      :catch => 45, :exp => 142,
      :moves => [[1, :CLAW], [1, :SPARK_SPIT], [14, :FLAME_FANG], [16, :BITE], [24, :FOCUS], [30, :INFERNO], [38, :DARK_WAVE]],
      :desc => "붉은 비늘로 몸을 감싼 용. 밤이 되면 비늘이 검게 물든다고 한다." },
    :MULKKOMI => { :name => "물꼬미", :types => [WATER], :base => [44, 48, 62, 45],
      :catch => 45, :exp => 63, :evo => [16, :NEOULKKORI],
      :moves => [[1, :HEADBUTT], [1, :GLARE], [6, :DROPLET], [10, :HARDEN], [14, :STREAM], [22, :CRUSH], [28, :TIDAL]],
      :desc => "개울가에 사는 작은 수달. 꼬리로 물을 튀겨 장난을 친다." },
    :NEOULKKORI => { :name => "너울꼬리", :types => [WATER], :base => [70, 66, 82, 62],
      :catch => 45, :exp => 142,
      :moves => [[1, :HEADBUTT], [1, :DROPLET], [14, :STREAM], [24, :CRUSH], [30, :TIDAL], [36, :QUAKE]],
      :desc => "거대한 꼬리로 파도를 일으킨다. 어부들의 수호신으로 여겨진다." },
    :SSAKDOL => { :name => "싹돌이", :types => [GRASS], :base => [45, 49, 52, 45],
      :catch => 45, :exp => 64, :evo => [16, :SUPDOL],
      :moves => [[1, :HEADBUTT], [1, :SNARL], [6, :VINE_LASH], [10, :HARDEN], [14, :LEAF_BLADE], [22, :MUD], [28, :FOREST]],
      :desc => "등에 새싹이 난 아기 거북. 햇볕을 쬐면 새싹이 쑥쑥 자란다." },
    :SUPDOL => { :name => "숲돌이", :types => [GRASS, GROUND], :base => [68, 70, 80, 52],
      :catch => 45, :exp => 142,
      :moves => [[1, :HEADBUTT], [1, :VINE_LASH], [14, :LEAF_BLADE], [16, :MUD], [26, :HARDEN], [30, :FOREST], [38, :QUAKE]],
      :desc => "등껍질 위에 작은 숲이 자란다. 숲 속 새들의 쉼터가 된다." },
    :JJIKJWI => { :name => "찍찍쥐", :types => [NORMAL], :base => [30, 56, 35, 72],
      :catch => 255, :exp => 51, :evo => [18, :KEUNJWI],
      :moves => [[1, :HEADBUTT], [1, :GLARE], [5, :DASH], [12, :BITE], [20, :CRUSH]],
      :desc => "어디에나 사는 흔한 쥐. 무엇이든 갉아 먹는다." },
    :KEUNJWI => { :name => "큰찍쥐", :types => [NORMAL], :base => [55, 81, 60, 97],
      :catch => 127, :exp => 145,
      :moves => [[1, :HEADBUTT], [1, :DASH], [12, :BITE], [18, :FOCUS], [24, :CRUSH]],
      :desc => "앞니가 평생 자란다. 바위도 갉아서 구멍을 낸다." },
    :SAEBYEOK => { :name => "새벽새", :types => [NORMAL, FLYING], :base => [40, 45, 40, 56],
      :catch => 255, :exp => 50, :evo => [18, :HANEULMAE],
      :moves => [[1, :PECK], [1, :SNARL], [7, :DASH], [13, :GALE], [21, :FOCUS]],
      :desc => "해가 뜨기 직전에 맑게 우는 작은 새." },
    :HANEULMAE => { :name => "하늘매", :types => [NORMAL, FLYING], :base => [63, 70, 58, 81],
      :catch => 120, :exp => 140,
      :moves => [[1, :PECK], [1, :DASH], [13, :GALE], [22, :FOCUS], [30, :CRUSH]],
      :desc => "구름 위까지 날아올라 먹이를 노린다." },
    :JJIRIBEOL => { :name => "찌릿벌", :types => [ELECTRIC], :base => [35, 55, 40, 90],
      :catch => 190, :exp => 82,
      :moves => [[1, :ZAP], [1, :GLARE], [8, :DASH], [15, :FOCUS], [26, :THUNDER]],
      :desc => "날갯짓으로 정전기를 모은다. 무리 지어 다니면 번개가 친다." },
    :DOLMENGI => { :name => "돌멩군", :types => [GROUND], :base => [40, 80, 100, 20],
      :catch => 255, :exp => 86,
      :moves => [[1, :HEADBUTT], [1, :HARDEN], [6, :MUD], [16, :CRUSH], [30, :QUAKE]],
      :desc => "길가의 돌인 척하며 잠을 잔다. 모르고 밟으면 화를 낸다." },
    :GEURIMJA => { :name => "그림자박쥐", :types => [DARK, FLYING], :base => [40, 45, 35, 55],
      :catch => 255, :exp => 54,
      :moves => [[1, :BITE], [1, :SNARL], [9, :PECK], [15, :GALE], [27, :DARK_WAVE]],
      :desc => "동굴 속 어둠에 녹아든다. 빛을 싫어한다." },
    :CRIMSON => { :name => "크림슨", :types => [DARK, FIRE], :base => [90, 100, 90, 95],
      :catch => 3, :exp => 220,
      :moves => [[1, :BITE], [1, :FLAME_FANG], [30, :INFERNO], [40, :DARK_WAVE], [50, :FOCUS]],
      :desc => "붉은 달이 뜨는 밤에만 모습을 드러낸다는 전설의 몬스터." },
  }

  # 도감 순서
  DEX_ORDER = [:HWAROONG, :HWARYONG, :MULKKOMI, :NEOULKKORI, :SSAKDOL, :SUPDOL,
               :JJIKJWI, :KEUNJWI, :SAEBYEOK, :HANEULMAE, :JJIRIBEOL, :DOLMENGI,
               :GEURIMJA, :CRIMSON]

  #--------------------------------------------------------------------------
  # 헬퍼
  #--------------------------------------------------------------------------
  def self.species(id)
    s = SPECIES[id]
    raise "[몬스터] 존재하지 않는 종족: #{id.inspect}" if s == nil
    return s
  end

  def self.move(id)
    m = MOVES[id]
    raise "[몬스터] 존재하지 않는 기술: #{id.inspect}" if m == nil
    return m
  end

  def self.type_name(t)
    return "???" if t < 0
    return TYPE_NAMES[t]
  end

  def self.effectiveness(move_type, def_types)
    return 1.0 if move_type < 0
    rate = 1.0
    row = TYPE_CHART[move_type] || {}
    for t in def_types
      rate *= row[t] if row.key?(t)
    end
    return rate
  end

  # 레벨 n 에 필요한 누적 경험치 (중간 빠름: n^3)
  def self.exp_for(level)
    return 0 if level <= 1
    return level * level * level
  end

  # 한국어 조사: josa("화룡이", "이", "가") → "화룡이가"
  def self.josa(word, with_final, without_final)
    code = word.to_s.unpack("U*").last.to_i
    if code >= 0xAC00 and code <= 0xD7A3
      final = (code - 0xAC00) % 28
      # "으로/로" 는 ㄹ 받침이면 "로"
      if with_final == "으로" and final == 8
        return word + without_final
      end
      return word + (final != 0 ? with_final : without_final)
    end
    return word + without_final
  end
end
#==============================================================================
# ■ [몬스터 시스템 02] 몬스터 객체 / 파티 / 이벤트용 명령 (Mon)
#==============================================================================

#==============================================================================
# ■ Game_MonMove : 몬스터가 가진 기술 한 칸
#==============================================================================
class Game_MonMove
  attr_reader   :id
  attr_accessor :pp

  def initialize(id)
    @id = id
    @pp = max_pp
  end

  def data;    return MonData.move(@id);  end
  def name;    return data[:name];        end
  def type;    return data[:type];        end
  def power;   return data[:power];       end
  def acc;     return data[:acc];         end
  def max_pp;  return data[:pp];          end
  def effect;  return data[:effect];      end
end

#==============================================================================
# ■ Game_Monster : 몬스터 한 마리
#==============================================================================
class Game_Monster
  attr_reader   :species, :level, :iv, :moves
  attr_accessor :hp, :exp, :nickname

  def initialize(species, level)
    MonData.species(species)  # 존재 확인
    @species  = species
    @level    = [[level, 1].max, MonConfig::MAX_LEVEL].min
    @iv       = Array.new(4) { rand(16) }
    @exp      = MonData.exp_for(@level)
    @nickname = nil
    @moves    = []
    init_moves
    @hp = maxhp
  end

  def data;   return MonData.species(@species); end
  def name;   return (@nickname || data[:name]); end
  def types;  return data[:types];               end

  #--------------------------------------------------------------------------
  # 능력치
  #--------------------------------------------------------------------------
  def stat(i)
    base = data[:base][i]
    if i == 0
      return (base * 2 + @iv[0]) * @level / 100 + @level + 10
    end
    return (base * 2 + @iv[i]) * @level / 100 + 5
  end
  def maxhp;   return stat(0); end
  def attack;  return stat(1); end
  def defense; return stat(2); end
  def speed;   return stat(3); end

  def fainted?; return @hp <= 0; end

  #--------------------------------------------------------------------------
  # 기술
  #--------------------------------------------------------------------------
  def init_moves
    list = []
    for lv, mid in data[:moves]
      next if lv > @level
      list.delete(mid)
      list.push(mid)
    end
    list = list[-4, 4] if list.size > 4
    @moves = []
    for mid in list
      @moves.push(Game_MonMove.new(mid))
    end
  end

  def has_move?(id)
    for m in @moves
      return true if m.id == id
    end
    return false
  end

  # 빈칸이 있으면 배우고 true
  def learn_move(id)
    return true if has_move?(id)
    return false if @moves.size >= 4
    @moves.push(Game_MonMove.new(id))
    return true
  end

  def replace_move(index, id)
    @moves[index] = Game_MonMove.new(id)
  end

  def usable_moves
    return @moves.select { |m| m.pp > 0 }
  end

  # 해당 레벨에 새로 배우는 기술 목록
  def moves_at(level)
    result = []
    for lv, mid in data[:moves]
      result.push(mid) if lv == level
    end
    return result
  end

  #--------------------------------------------------------------------------
  # 경험치 / 레벨
  #--------------------------------------------------------------------------
  def next_exp
    return MonData.exp_for(@level + 1)
  end

  def can_level_up?
    return (@level < MonConfig::MAX_LEVEL and @exp >= next_exp)
  end

  # 레벨 1 업. 늘어난 최대 HP 만큼 현재 HP 도 증가
  def level_up!
    old = maxhp
    @level += 1
    @hp += maxhp - old unless fainted?
  end

  # 전투 밖에서 경험치 주기 (사탕 아이템 등). 새 기술은 빈칸이 있을 때만 배움
  def gain_exp(amount)
    @exp += amount
    while can_level_up?
      level_up!
      for mid in moves_at(@level)
        learn_move(mid)
      end
    end
  end

  def evolution_target
    evo = data[:evo]
    return nil if evo == nil
    return evo[1] if @level >= evo[0]
    return nil
  end

  def evolve!(target)
    old = maxhp
    keep_nick = (@nickname != nil)
    @species = target
    @hp += maxhp - old unless fainted?
    @nickname = nil unless keep_nick
  end

  #--------------------------------------------------------------------------
  # 회복
  #--------------------------------------------------------------------------
  def heal_all
    @hp = maxhp
    for m in @moves
      m.pp = m.max_pp
    end
  end

  def heal_hp(amount)
    old = @hp
    @hp = [@hp + amount, maxhp].min
    return @hp - old
  end
end

#==============================================================================
# ■ Game_Party 확장 : 몬스터 파티 / 박스 / 도감 기록 (세이브 파일에 함께 저장됨)
#==============================================================================
class Game_Party
  def monsters;    @monsters    ||= []; return @monsters;    end
  def mon_box;     @mon_box     ||= []; return @mon_box;     end
  def mon_seen;    @mon_seen    ||= []; return @mon_seen;    end
  def mon_caught;  @mon_caught  ||= []; return @mon_caught;  end

  def mon_see(species)
    mon_seen.push(species) unless mon_seen.include?(species)
  end

  def mon_catch(species)
    mon_see(species)
    mon_caught.push(species) unless mon_caught.include?(species)
  end

  # 파티에 넣고, 꽉 차면 박스로. 반환값 :party / :box
  def add_monster(mon)
    mon_catch(mon.species)
    if monsters.size < MonConfig::MAX_PARTY
      monsters.push(mon)
      return :party
    end
    mon_box.push(mon)
    return :box
  end

  def first_able_monster
    for m in monsters
      return m unless m.fainted?
    end
    return nil
  end

  def able_monster_count
    return monsters.select { |m| !m.fainted? }.size
  end
end

#==============================================================================
# ■ Game_Temp 확장 : 장면 호출 예약
#==============================================================================
class Game_Temp
  attr_accessor :mon_call      # [:battle, 옵션] / [:party] / [:pc] / [:starter] / [:dex]
end

#==============================================================================
# ■ Mon : 이벤트의 "스크립트" 명령에서 부르는 짧은 명령어 모음
#------------------------------------------------------------------------------
#  Mon.give(:HWAROONG, 5)           몬스터 주기
#  Mon.wild(:CRIMSON, 40)           야생 전투 (고정 심볼 등)
#  Mon.trainer("소년 민수", [[:JJIKJWI, 4], [:SAEBYEOK, 5]], 120)
#                                    트레이너 전투 (이름, 파티, 상금)
#  Mon.rival([[:HWAROONG, 5]], [[:MULKKOMI, 5]], [[:SSAKDOL, 5]], "라이벌 레이")
#                                    주인공이 고른 스타팅에 따라 상대 파티를 바꿈
#  Mon.heal                         전원 회복 (센터)
#  Mon.party / Mon.pc / Mon.dex / Mon.starter   각 화면 열기
#  Mon.has?(:CRIMSON)               가지고 있는지 (조건 분기 > 스크립트)
#  Mon.count                        파티 마리 수
#  Mon.caught_count                 도감 등록 수
#==============================================================================
module Mon
  def self.give(species, level = 5)
    $game_party.add_monster(Game_Monster.new(species, level))
    return true
  end

  def self.wild(species, level, options = {})
    unless $game_party.first_able_monster
      set_result(2)
      return true
    end
    opt = { :enemies => [Game_Monster.new(species, level)], :wild => true }
    opt[:can_lose] = options[:can_lose] if options.key?(:can_lose)
    opt[:can_escape] = options[:can_escape] if options.key?(:can_escape)
    $game_temp.mon_call = [:battle, opt]
    return true
  end

  # can_lose: true 로 하면 져도 전멸 처리 없이 이벤트가 계속됨 (라이벌 첫 전투 등)
  def self.trainer(name, party, money = 0, can_lose = false)
    unless $game_party.first_able_monster
      set_result(2)
      return true
    end
    enemies = []
    for sp, lv in party
      enemies.push(Game_Monster.new(sp, lv))
    end
    $game_temp.mon_call = [:battle, { :enemies => enemies, :wild => false,
      :trainer => name, :money => money, :can_lose => can_lose }]
    return true
  end

  def self.rival(party1, party2, party3, name = "라이벌", money = 0, can_lose = false)
    # 주인공이 1번(불)을 고르면 라이벌은 물 등, 표는 이벤트 쪽에서 정하세요
    case $game_variables[MonConfig::STARTER_VARIABLE]
    when 1 then party = party1
    when 2 then party = party2
    else        party = party3
    end
    return trainer(name, party, money, can_lose)
  end

  def self.heal
    for m in $game_party.monsters
      m.heal_all
    end
    return true
  end

  def self.party;   $game_temp.mon_call = [:party];   return true; end
  def self.pc;      $game_temp.mon_call = [:pc];      return true; end
  def self.dex;     $game_temp.mon_call = [:dex];     return true; end
  def self.starter; $game_temp.mon_call = [:starter]; return true; end

  def self.has?(species)
    for m in $game_party.monsters + $game_party.mon_box
      return true if m.species == species
    end
    return false
  end

  def self.count;        return $game_party.monsters.size;    end
  def self.caught_count; return $game_party.mon_caught.size;  end

  def self.set_result(code)
    var = MonConfig::RESULT_VARIABLE
    if var > 0
      $game_variables[var] = code
      $game_map.need_refresh = true
    end
  end
end
#==============================================================================
# ■ [몬스터 시스템 03] 그래픽 / 공용 윈도우
#------------------------------------------------------------------------------
#  Graphics/Battlers/ 에 종족 :graphic (없으면 심볼 이름, 예: HWAROONG.png)
#  파일이 있으면 그 그림을, 없으면 타입 색 도형을 자동으로 그립니다.
#==============================================================================

module MonGraphics
  @cache = {}

  def self.type_color(t, alpha = 255)
    c = (t >= 0 ? MonData::TYPE_COLORS[t] : [160, 160, 160])
    return Color.new(c[0], c[1], c[2], alpha)
  end

  # 몬스터 그림
  def self.bitmap(species)
    data = MonData.species(species)
    name = (data[:graphic] || species.to_s)
    begin
      return RPG::Cache.battler(name, 0)
    rescue StandardError
    end
    key = species
    if @cache[key] == nil or @cache[key].disposed?
      @cache[key] = make_placeholder(data)
    end
    return @cache[key]
  end

  # 타원 채우기
  def self.fill_ellipse(bmp, cx, cy, rx, ry, color)
    for dy in -ry..ry
      w = (rx * Math.sqrt(1.0 - (dy.to_f / ry) ** 2)).to_i
      bmp.fill_rect(cx - w, cy + dy, w * 2 + 1, 1, color)
    end
  end

  def self.make_placeholder(data)
    bmp = Bitmap.new(160, 160)
    t1 = data[:types][0]
    t2 = (data[:types][1] || t1)
    dark = type_color(t1)
    dark = Color.new(dark.red * 0.5, dark.green * 0.5, dark.blue * 0.5)
    # 몸통 / 귀 / 눈
    fill_ellipse(bmp, 80, 98, 58, 52, dark)
    fill_ellipse(bmp, 80, 98, 54, 48, type_color(t1))
    fill_ellipse(bmp, 80, 112, 34, 26, type_color(t2))
    fill_ellipse(bmp, 42, 50, 14, 22, dark)
    fill_ellipse(bmp, 118, 50, 14, 22, dark)
    fill_ellipse(bmp, 42, 52, 10, 17, type_color(t1))
    fill_ellipse(bmp, 118, 52, 10, 17, type_color(t1))
    white = Color.new(255, 255, 255)
    black = Color.new(24, 24, 32)
    fill_ellipse(bmp, 60, 84, 11, 13, white)
    fill_ellipse(bmp, 100, 84, 11, 13, white)
    fill_ellipse(bmp, 62, 86, 5, 7, black)
    fill_ellipse(bmp, 98, 86, 5, 7, black)
    bmp.font.size = 18
    bmp.font.color = white
    bmp.draw_text(0, 138, 160, 22, data[:name], 1)
    return bmp
  end

  # 포획구 그림
  def self.ball_bitmap
    if @ball == nil or @ball.disposed?
      @ball = Bitmap.new(24, 24)
      fill_ellipse(@ball, 12, 12, 11, 11, Color.new(24, 24, 24))
      fill_ellipse(@ball, 12, 12, 10, 10, Color.new(240, 240, 240))
      for y in 2..11
        w = (10 * Math.sqrt(1.0 - ((y - 12).to_f / 10) ** 2)).to_i
        @ball.fill_rect(12 - w, y, w * 2 + 1, 1, Color.new(220, 40, 40))
      end
      @ball.fill_rect(1, 11, 22, 2, Color.new(24, 24, 24))
      fill_ellipse(@ball, 12, 12, 3, 3, Color.new(24, 24, 24))
      fill_ellipse(@ball, 12, 12, 2, 2, Color.new(255, 255, 255))
    end
    return @ball
  end

  # 세로 그라데이션 (RGSS1 에는 gradient_fill_rect 가 없음)
  def self.vgradient(bmp, x, y, w, h, c1, c2)
    for i in 0...h
      r = i.to_f / [h - 1, 1].max
      c = Color.new(c1.red + (c2.red - c1.red) * r, c1.green + (c2.green - c1.green) * r,
                    c1.blue + (c2.blue - c1.blue) * r)
      bmp.fill_rect(x, y + i, w, 1, c)
    end
  end

  # 글자 단위로 나눠 폭에 맞게 줄바꿈
  def self.wrap(bitmap, text, width)
    lines = []
    for para in text.split("\n")
      line = ""
      for code in para.unpack("U*")
        ch = [code].pack("U")
        if bitmap.text_size(line + ch).width > width and line != ""
          lines.push(line)
          line = ""
        end
        line += ch
      end
      lines.push(line)
    end
    return lines
  end
end

#==============================================================================
# ■ Window_Base 확장 : 몬스터용 그리기 함수
#==============================================================================
class Window_Base < Window
  def draw_mon_bar(x, y, w, h, rate, color)
    rate = [[rate, 0.0].max, 1.0].min
    self.contents.fill_rect(x, y, w, h, Color.new(32, 32, 40))
    self.contents.fill_rect(x + 1, y + 1, w - 2, h - 2, Color.new(80, 80, 88))
    self.contents.fill_rect(x + 1, y + 1, ((w - 2) * rate).to_i, h - 2, color)
  end

  def mon_hp_color(rate)
    return Color.new(80, 208, 96)  if rate > 0.5
    return Color.new(240, 200, 48) if rate > 0.2
    return Color.new(232, 64, 48)
  end

  def draw_mon_hp_bar(mon, x, y, w, hp = nil)
    hp = mon.hp if hp == nil
    rate = hp.to_f / mon.maxhp
    self.contents.font.color = system_color
    self.contents.font.size = 16
    self.contents.draw_text(x, y - 4, 28, 18, "HP")
    draw_mon_bar(x + 28, y, w - 28, 10, rate, mon_hp_color(rate))
    self.contents.font.size = Font.default_size
  end

  def draw_mon_type(t, x, y)
    self.contents.fill_rect(x, y + 4, 56, 22, MonGraphics.type_color(t))
    self.contents.font.color = Color.new(255, 255, 255)
    self.contents.font.size = 16
    self.contents.draw_text(x, y + 4, 56, 22, MonData.type_name(t), 1)
    self.contents.font.size = Font.default_size
  end

  def draw_mon_text_lines(text, x, y, w, line_h = 28)
    lines = MonGraphics.wrap(self.contents, text, w)
    for i in 0...lines.size
      self.contents.draw_text(x, y + i * line_h, w, line_h, lines[i])
    end
  end
end

#==============================================================================
# ■ Window_MonParty : 파티 목록 (파티 화면 / 전투 중 교체 / 회복약 대상)
#==============================================================================
class Window_MonParty < Window_Selectable
  attr_accessor :mark_index

  def initialize(x, y, list = nil, width = 320)
    super(x, y, width, MonConfig::MAX_PARTY * 32 + 32)
    @list = list
    @mark_index = -1
    self.index = 0
    refresh
  end

  def list; return (@list || $game_party.monsters); end
  def mon;  return list[self.index];                end

  def refresh
    self.contents.dispose if self.contents != nil
    @item_max = list.size
    self.contents = Bitmap.new(width - 32, [@item_max, 1].max * 32)
    for i in 0...@item_max
      draw_item(i)
    end
  end

  def draw_item(i)
    m = list[i]
    y = i * 32
    if i == @mark_index
      self.contents.fill_rect(0, y, contents.width, 32, Color.new(255, 255, 255, 64))
    end
    self.contents.font.color = (m.fainted? ? disabled_color : normal_color)
    bw = contents.width - 164
    self.contents.draw_text(4, y, 104, 32, m.name)
    self.contents.draw_text(108, y, 52, 32, "Lv" + m.level.to_s)
    draw_mon_hp_bar(m, 164, y + 6, bw)
    self.contents.font.size = 14
    self.contents.draw_text(164, y + 14, bw, 18, "#{m.hp}/#{m.maxhp}", 2)
    self.contents.font.size = Font.default_size
  end
end

#==============================================================================
# ■ Window_MonSummary : 몬스터 상세 정보
#==============================================================================
class Window_MonSummary < Window_Base
  def initialize(x, y, w, h)
    super(x, y, w, h)
    self.contents = Bitmap.new(w - 32, h - 32)
    @mon = nil
  end

  def set(mon)
    return if @mon == mon and mon != nil and @last_hp == mon.hp
    @mon = mon
    @last_hp = (mon ? mon.hp : nil)
    refresh
  end

  def refresh
    self.contents.clear
    return if @mon == nil
    m = @mon
    bmp = MonGraphics.bitmap(m.species)
    self.contents.stretch_blt(Rect.new(0, 0, 112, 112), bmp, bmp.rect)
    self.contents.font.color = normal_color
    self.contents.draw_text(124, 0, 200, 32, m.name)
    self.contents.draw_text(124, 28, 200, 32, "Lv " + m.level.to_s)
    for i in 0...m.types.size
      draw_mon_type(m.types[i], 124 + i * 62, 56)
    end
    draw_mon_hp_bar(m, 124, 96, 180)
    self.contents.draw_text(124, 100, 180, 32, "#{m.hp} / #{m.maxhp}", 2)
    y = 136
    labels = ["공격", "방어", "스피드"]
    values = [m.attack, m.defense, m.speed]
    for i in 0...3
      self.contents.font.color = system_color
      self.contents.draw_text(0 + i * 110, y, 60, 32, labels[i])
      self.contents.font.color = normal_color
      self.contents.draw_text(0 + i * 110, y, 96, 32, values[i].to_s, 2)
    end
    y += 32
    self.contents.font.color = system_color
    self.contents.draw_text(0, y, 160, 32, "다음 레벨까지")
    self.contents.font.color = normal_color
    rest = (m.level >= MonConfig::MAX_LEVEL ? 0 : m.next_exp - m.exp)
    self.contents.draw_text(0, y, 316, 32, rest.to_s + " EXP", 2)
    y += 40
    for mv in m.moves
      self.contents.fill_rect(0, y + 6, 6, 20, MonGraphics.type_color(mv.type))
      self.contents.font.color = normal_color
      self.contents.draw_text(12, y, 180, 32, mv.name)
      self.contents.draw_text(170, y, 146, 32, "PP #{mv.pp}/#{mv.max_pp}", 2)
      y += 30
    end
    y = [y, 336].max + 4
    self.contents.font.size = 16
    self.contents.font.color = normal_color
    draw_mon_text_lines(m.data[:desc], 0, y, contents.width, 20)
    self.contents.font.size = Font.default_size
  end
end

#==============================================================================
# ■ Window_MonHelp : 한 줄 안내
#==============================================================================
class Window_MonHelp < Window_Base
  def initialize(x, y, w, h = 64)
    super(x, y, w, h)
    self.contents = Bitmap.new(w - 32, h - 32)
  end

  def set_text(text)
    return if @text == text
    @text = text
    self.contents.clear
    self.contents.font.color = normal_color
    draw_mon_text_lines(text, 0, 0, contents.width, 32)
  end
end
#==============================================================================
# ■ [몬스터 시스템 04] 전투 화면 (Scene_MonBattle)
#------------------------------------------------------------------------------
#  1:1 턴제 전투. 싸운다 / 가방 / 몬스터 / 도망
#  타입 상성, 자속 보정(1.5배), 급소, 능력 랭크, 포획, 경험치, 레벨업,
#  기술 습득, 진화, 트레이너 연전, 상금, 전멸 처리를 지원합니다.
#==============================================================================

#==============================================================================
# ■ Window_MonStatus : 이름 / 레벨 / HP 바 (적·아군)
#==============================================================================
class Window_MonStatus < Window_Base
  attr_reader :display_hp

  def initialize(x, y, is_player)
    @is_player = is_player
    super(x, y, 300, is_player ? 112 : 80)
    self.contents = Bitmap.new(width - 32, height - 32)
    self.back_opacity = 200
    @mon = nil
  end

  def set(mon)
    @mon = mon
    @display_hp = mon.hp
    refresh
  end

  def refresh
    self.contents.clear
    return if @mon == nil
    m = @mon
    self.contents.font.color = normal_color
    self.contents.draw_text(0, -4, 180, 32, m.name)
    self.contents.draw_text(180, -4, 88, 32, "Lv" + m.level.to_s, 2)
    if !@is_player and $game_party.mon_caught.include?(m.species)
      self.contents.blt(150, 2, MonGraphics.ball_bitmap, Rect.new(0, 0, 24, 24), 160)
    end
    draw_mon_hp_bar(m, 0, 30, 268, @display_hp)
    if @is_player
      self.contents.draw_text(0, 36, 268, 32, "#{@display_hp} / #{m.maxhp}", 2)
      cur  = MonData.exp_for(m.level)
      nxt  = m.next_exp
      rate = (m.level >= MonConfig::MAX_LEVEL ? 0 : (m.exp - cur).to_f / [nxt - cur, 1].max)
      draw_mon_bar(28, 70, 240, 6, rate, Color.new(80, 168, 248))
      self.contents.font.size = 14
      self.contents.font.color = system_color
      self.contents.draw_text(0, 62, 28, 18, "EXP")
      self.contents.font.size = Font.default_size
    end
  end

  def hp_moving?
    return (@mon != nil and @display_hp != @mon.hp)
  end

  def update
    super
    return unless hp_moving?
    step = [@mon.maxhp / 48, 1].max
    if @display_hp > @mon.hp
      @display_hp = [@display_hp - step, @mon.hp].max
    else
      @display_hp = [@display_hp + step, @mon.hp].min
    end
    refresh
  end
end

#==============================================================================
# ■ Window_MonMoves : 기술 선택 (2x2)
#==============================================================================
class Window_MonMoves < Window_Selectable
  def initialize
    super(0, 352, 440, 128)
    @column_max = 2
    self.contents = Bitmap.new(width - 32, height - 32)
    self.index = 0
  end

  def set(mon)
    @mon = mon
    @item_max = mon.moves.size
    self.index = [self.index, @item_max - 1].min
    refresh
  end

  def move; return @mon.moves[self.index]; end

  def refresh
    self.contents.clear
    cw = width / @column_max - 32
    for i in 0...@item_max
      mv = @mon.moves[i]
      x = i % 2 * (cw + 32)
      y = i / 2 * 32
      self.contents.fill_rect(x + 2, y + 8, 6, 18, MonGraphics.type_color(mv.type))
      self.contents.font.color = (mv.pp > 0 ? normal_color : disabled_color)
      self.contents.draw_text(x + 14, y, cw - 14, 32, mv.name)
    end
  end
end

class Window_MonMoveInfo < Window_Base
  def initialize
    super(440, 352, 200, 128)
    self.contents = Bitmap.new(width - 32, height - 32)
  end

  def set(move)
    return if @move == move and @pp == move.pp
    @move = move
    @pp = move.pp
    self.contents.clear
    self.contents.font.color = system_color
    self.contents.draw_text(0, 0, 60, 32, "PP")
    self.contents.draw_text(0, 32, 60, 32, "타입")
    self.contents.draw_text(0, 64, 60, 32, "위력")
    self.contents.font.color = (move.pp > 0 ? normal_color : knockout_color)
    self.contents.draw_text(60, 0, 108, 32, "#{move.pp}/#{move.max_pp}", 2)
    self.contents.font.color = normal_color
    self.contents.draw_text(60, 32, 108, 32, MonData.type_name(move.type), 2)
    self.contents.draw_text(60, 64, 108, 32, (move.power > 0 ? move.power.to_s : "-"), 2)
  end
end

#==============================================================================
# ■ Window_MonBag : 전투 중 가방 (포획구·회복약)
#==============================================================================
class Window_MonBag < Window_Selectable
  def initialize
    super(160, 64, 320, 256)
    self.index = 0
    refresh
  end

  def item_id; return @data[self.index]; end
  def empty?;  return @data.empty?;      end

  def refresh
    @data = []
    for id in MonConfig::BALL_ITEMS.keys.sort + MonConfig::HEAL_ITEMS.keys.sort
      next if $data_items[id] == nil
      @data.push(id) if $game_party.item_number(id) > 0
    end
    @item_max = @data.size
    self.contents.dispose if self.contents != nil
    self.contents = Bitmap.new(width - 32, [@item_max, 1].max * 32)
    for i in 0...@item_max
      item = $data_items[@data[i]]
      self.contents.font.color = normal_color
      self.contents.draw_text(4, i * 32, 200, 32, item.name)
      self.contents.draw_text(200, i * 32, 84, 32, "x" + $game_party.item_number(@data[i]).to_s, 2)
    end
  end
end

#==============================================================================
# ■ Scene_MonBattle
#==============================================================================
class Scene_MonBattle
  ENEMY_POS = [480, 196]   # 스프라이트 발 위치
  ACTOR_POS = [170, 350]

  def initialize(opt)
    @enemies    = opt[:enemies]
    @wild       = opt[:wild]
    @trainer    = opt[:trainer]
    @money      = (opt[:money] || 0)
    @can_lose   = (opt.key?(:can_lose) ? opt[:can_lose] : false)
    @can_escape = (opt.key?(:can_escape) ? opt[:can_escape] : @wild)
  end

  #--------------------------------------------------------------------------
  # 메인
  #--------------------------------------------------------------------------
  def main
    @enemy = @enemies[0]
    @actor = $game_party.first_able_monster
    @participants = [@actor]
    @leveled = []
    @actor_stage = [0, 0]
    @enemy_stage = [0, 0]
    @escape_tries = 0
    @result = nil
    $game_party.mon_see(@enemy.species)
    create_all
    Graphics.transition(20)
    battle_intro
    until @result
      turn
    end
    evolution_phase if @result != :lose
    Graphics.freeze
    dispose_all
    finish
  end

  def create_all
    @viewport = Viewport.new(0, 0, 640, 480)
    @back = Sprite.new(@viewport)
    name = $game_map.battleback_name
    if name != nil and name != ""
      @back.bitmap = RPG::Cache.battleback(name)
      @own_back = false
    else
      @back.bitmap = Bitmap.new(640, 480)
      b = @back.bitmap
      MonGraphics.vgradient(b, 0, 0, 640, 240, Color.new(120, 176, 232), Color.new(200, 232, 248))
      MonGraphics.vgradient(b, 0, 240, 640, 240, Color.new(136, 192, 104), Color.new(88, 144, 72))
      MonGraphics.fill_ellipse(b, ENEMY_POS[0], ENEMY_POS[1] - 6, 120, 28, Color.new(72, 128, 64))
      MonGraphics.fill_ellipse(b, ACTOR_POS[0], ACTOR_POS[1] - 6, 140, 32, Color.new(72, 128, 64))
      @own_back = true
    end
    @enemy_sprite = Sprite.new(@viewport)
    @enemy_sprite.z = 10
    @actor_sprite = Sprite.new(@viewport)
    @actor_sprite.z = 20
    @actor_sprite.mirror = true
    @ball_sprite = Sprite.new(@viewport)
    @ball_sprite.bitmap = MonGraphics.ball_bitmap
    @ball_sprite.ox = 12
    @ball_sprite.oy = 12
    @ball_sprite.z = 30
    @ball_sprite.visible = false
    set_sprite(@enemy_sprite, @enemy, ENEMY_POS)
    @actor_sprite.visible = false
    @enemy_window = Window_MonStatus.new(16, 16, false)
    @enemy_window.set(@enemy)
    @actor_window = Window_MonStatus.new(324, 232, true)
    @actor_window.visible = false
    @message = Window_MonHelp.new(0, 352, 640, 128)
    @message.z = 100
    @command = Window_Command.new(200, ["싸운다", "가방", "몬스터", "도망친다"])
    @command.x = 440
    @command.y = 320
    @command.z = 110
    @command.visible = false
    @command.active = false
    @moves = Window_MonMoves.new
    @moves.z = 110
    @moves.visible = false
    @moves.active = false
    @move_info = Window_MonMoveInfo.new
    @move_info.z = 110
    @move_info.visible = false
    @windows = [@enemy_window, @actor_window, @message, @command, @moves, @move_info]
  end

  def dispose_all
    for w in @windows
      w.dispose
    end
    @back.bitmap.dispose if @own_back
    for s in [@back, @enemy_sprite, @actor_sprite, @ball_sprite]
      s.dispose
    end
    @viewport.dispose
  end

  def set_sprite(sprite, mon, pos)
    sprite.bitmap = MonGraphics.bitmap(mon.species)
    sprite.ox = sprite.bitmap.width / 2
    sprite.oy = sprite.bitmap.height
    sprite.x = pos[0]
    sprite.y = pos[1]
    sprite.zoom_x = sprite.zoom_y = 1.0
    sprite.opacity = 255
    sprite.visible = true
  end

  #--------------------------------------------------------------------------
  # 공용 대기 루프
  #--------------------------------------------------------------------------
  def update_basic
    Graphics.update
    Input.update
    for w in @windows
      w.update if w.visible
    end
    @enemy_sprite.update
    @actor_sprite.update
  end

  def wait(frames)
    frames.times { update_basic }
  end

  def wait_hp
    update_basic while @enemy_window.hp_moving? or @actor_window.hp_moving?
  end

  # 메시지 출력 후 결정키 대기
  def msg(text, need_input = true)
    @message.set_text(text)
    wait(8)
    return unless need_input
    loop do
      update_basic
      break if Input.trigger?(Input::C) or Input.trigger?(Input::B)
    end
  end

  def label(mon)
    return mon.name if mon == @actor
    return "야생 " + mon.name if @wild
    return "상대 " + mon.name
  end

  def j(word, a, b); return MonData.josa(word, a, b); end

  #--------------------------------------------------------------------------
  # 연출
  #--------------------------------------------------------------------------
  def anim_send_out(sprite, mon, pos)
    set_sprite(sprite, mon, pos)
    for i in 1..12
      sprite.zoom_x = sprite.zoom_y = i / 12.0
      sprite.opacity = i * 21
      update_basic
    end
    sprite.zoom_x = sprite.zoom_y = 1.0
  end

  def anim_withdraw(sprite)
    for i in 1..10
      sprite.zoom_x = sprite.zoom_y = 1.0 - i / 10.0
      update_basic
    end
    sprite.visible = false
  end

  def anim_hit(sprite)
    MonConfig.play_se(MonConfig::HIT_SE)
    for i in 0...4
      sprite.visible = (i % 2 == 1)
      wait(4)
    end
    sprite.visible = true
  end

  def anim_attack(sprite, dir)
    for i in [6, 6, -6, -6]
      sprite.x += i * dir
      update_basic
    end
  end

  def anim_faint(sprite)
    for i in 1..16
      sprite.y += 4
      sprite.opacity -= 16
      update_basic
    end
    sprite.visible = false
  end

  #--------------------------------------------------------------------------
  # 시작
  #--------------------------------------------------------------------------
  def battle_intro
    if @wild
      msg("앗! 야생 " + j(@enemy.name, "이", "가") + " 튀어나왔다!")
    else
      msg(j(@trainer, "이", "가") + " 승부를 걸어왔다!")
      msg(j(@trainer, "은", "는") + " " + j(@enemy.name, "을", "를") + " 내보냈다!")
    end
    send_out_actor(@actor)
  end

  def send_out_actor(mon)
    @actor = mon
    @actor_stage = [0, 0]
    @participants.push(mon) unless @participants.include?(mon)
    @message.set_text("가랏! " + mon.name + "!")
    anim_send_out(@actor_sprite, mon, ACTOR_POS)
    @actor_window.set(mon)
    @actor_window.visible = true
    wait(20)
  end

  #--------------------------------------------------------------------------
  # 한 턴
  #--------------------------------------------------------------------------
  def turn
    action = player_command
    enemy_move = choose_enemy_move
    case action[0]
    when :run
      if try_escape
        $game_system.se_play($data_system.escape_se)
        msg("무사히 도망쳤다!")
        @result = :escape
        return
      end
      msg("도망칠 수 없었다!")
      enemy_turn(enemy_move)
    when :ball
      throw_ball(action[1])
      enemy_turn(enemy_move) unless @result
    when :heal
      use_heal(action[1], action[2])
      enemy_turn(enemy_move)
    when :switch
      msg("돌아와, " + @actor.name + "!", false)
      anim_withdraw(@actor_sprite)
      send_out_actor(action[1])
      enemy_turn(enemy_move)
    when :move
      act_first = actor_goes_first?(action[1], enemy_move)
      order = act_first ? [[@actor, @enemy, action[1]], [@enemy, @actor, enemy_move]] :
                          [[@enemy, @actor, enemy_move], [@actor, @enemy, action[1]]]
      for user, target, move in order
        next if user.fainted? or @result
        break if user != @actor and user != @enemy  # 교체됨
        execute_move(user, target, move)
        check_faint
      end
    end
  end

  def enemy_turn(move)
    return if @result or @enemy.fainted?
    execute_move(@enemy, @actor, move)
    check_faint
  end

  def actor_goes_first?(amove, emove)
    ap = (amove.effect == :priority ? 1 : 0)
    ep = (emove.effect == :priority ? 1 : 0)
    return ap > ep if ap != ep
    return @actor.speed > @enemy.speed if @actor.speed != @enemy.speed
    return rand(2) == 0
  end

  #--------------------------------------------------------------------------
  # 명령 입력
  #--------------------------------------------------------------------------
  def player_command
    loop do
      # 모든 기술 PP 가 0 이면 발버둥만 가능
      @message.set_text(j(@actor.name, "은", "는") + " 무엇을 할까?")
      @command.visible = true
      @command.active = true
      @command.index = 0 if @command.index < 0
      choice = nil
      loop do
        update_basic
        if Input.trigger?(Input::C)
          $game_system.se_play($data_system.decision_se)
          choice = @command.index
          break
        end
      end
      @command.active = false
      @command.visible = false
      case choice
      when 0
        if @actor.usable_moves.empty?
          msg(j(@actor.name, "은", "는") + " 쓸 수 있는 기술이 없다!")
          return [:move, Game_MonMove.new(:STRUGGLE)]
        end
        mv = choose_move
        return [:move, mv] if mv
      when 1
        r = choose_bag
        return r if r
      when 2
        target = choose_party(false)
        if target
          if target == @actor
            msg(j(target.name, "은", "는") + " 이미 싸우고 있다!")
          elsif target.fainted?
            msg(j(target.name, "은", "는") + " 싸울 수 없다!")
          else
            return [:switch, target]
          end
        end
      when 3
        unless @can_escape
          msg(@wild ? "도망칠 수 없다!" : "트레이너와의 승부에서 등을 보일 수는 없다!")
          next
        end
        return [:run]
      end
    end
  end

  def choose_move
    @moves.set(@actor)
    @moves.visible = @moves.active = true
    @move_info.visible = true
    result = nil
    loop do
      update_basic
      @move_info.set(@moves.move)
      if Input.trigger?(Input::B)
        $game_system.se_play($data_system.cancel_se)
        break
      end
      if Input.trigger?(Input::C)
        if @moves.move.pp <= 0
          $game_system.se_play($data_system.buzzer_se)
          next
        end
        $game_system.se_play($data_system.decision_se)
        result = @moves.move
        break
      end
    end
    @moves.visible = @moves.active = false
    @move_info.visible = false
    return result
  end

  def choose_bag
    bag = Window_MonBag.new
    bag.z = 200
    if bag.empty?
      bag.dispose
      msg("사용할 수 있는 도구가 없다!")
      return nil
    end
    @message.set_text("어떤 도구를 사용할까?")
    result = nil
    bag.active = true
    loop do
      Graphics.update
      Input.update
      bag.update
      if Input.trigger?(Input::B)
        $game_system.se_play($data_system.cancel_se)
        break
      end
      if Input.trigger?(Input::C)
        id = bag.item_id
        $game_system.se_play($data_system.decision_se)
        if MonConfig::BALL_ITEMS.key?(id)
          result = [:ball, id]
          break
        end
        bag.visible = false
        target = choose_party(false)
        bag.visible = true
        next if target == nil
        if target.fainted? or target.hp >= target.maxhp
          msg("사용해도 효과가 없다.")
          @message.set_text("어떤 도구를 사용할까?")
          next
        end
        result = [:heal, id, target]
        break
      end
    end
    bag.dispose
    return result
  end

  # forced = true 면 취소 불가 (쓰러졌을 때 교체)
  def choose_party(forced)
    win = Window_MonParty.new(160, 32)
    win.z = 200
    win.active = true
    info = Window_MonHelp.new(160, 32 + win.height, 320)
    info.z = 200
    info.set_text(forced ? "다음 몬스터를 고르세요" : "누구를 선택할까?")
    result = nil
    loop do
      Graphics.update
      Input.update
      win.update
      if Input.trigger?(Input::B) and !forced
        $game_system.se_play($data_system.cancel_se)
        break
      end
      if Input.trigger?(Input::C)
        m = win.mon
        if forced and (m.fainted? or m == @actor)
          $game_system.se_play($data_system.buzzer_se)
          next
        end
        $game_system.se_play($data_system.decision_se)
        result = m
        break
      end
    end
    win.dispose
    info.dispose
    return result
  end

  #--------------------------------------------------------------------------
  # 적 AI
  #--------------------------------------------------------------------------
  def choose_enemy_move
    usable = @enemy.usable_moves
    return Game_MonMove.new(:STRUGGLE) if usable.empty?
    if !@wild and rand(100) < 60
      best = usable[0]
      best_score = -1.0
      for mv in usable
        score = mv.power * MonData.effectiveness(mv.type, @actor.types)
        score *= 1.5 if @enemy.types.include?(mv.type)
        score = 20 if mv.power == 0
        if score > best_score
          best = mv
          best_score = score
        end
      end
      return best
    end
    return usable[rand(usable.size)]
  end

  #--------------------------------------------------------------------------
  # 기술 실행
  #--------------------------------------------------------------------------
  def stage_of(mon); return (mon == @actor ? @actor_stage : @enemy_stage); end

  def stage_mult(n)
    return (2 + n) / 2.0 if n >= 0
    return 2.0 / (2 - n)
  end

  def execute_move(user, target, move)
    move.pp -= 1 if move.id != :STRUGGLE and move.pp > 0
    msg(label(user) + "의 " + move.name + "!", false)
    anim_attack(user == @actor ? @actor_sprite : @enemy_sprite, user == @actor ? 1 : -1)
    wait(10)
    if rand(100) >= move.acc
      msg("그러나 " + label(user) + "의 공격은 빗나갔다!")
      return
    end
    if move.power > 0
      deal_damage(user, target, move)
    else
      apply_effect(user, target, move)
    end
  end

  def deal_damage(user, target, move)
    eff = MonData.effectiveness(move.type, target.types)
    if eff == 0
      msg(label(target) + "에게는 효과가 없는 것 같다...")
      return
    end
    atk = user.attack * stage_mult(stage_of(user)[0])
    dfn = target.defense * stage_mult(stage_of(target)[1])
    base = ((2.0 * user.level / 5 + 2) * move.power * atk / dfn) / 50 + 2
    base *= 1.5 if user.types.include?(move.type)
    crit = (rand(16) == 0)
    base *= 1.5 if crit
    base *= eff
    base *= (85 + rand(16)) / 100.0
    dmg = [base.to_i, 1].max
    dmg = [dmg, target.hp].min
    anim_hit(target == @actor ? @actor_sprite : @enemy_sprite)
    target.hp -= dmg
    wait_hp
    msg("급소에 맞았다!") if crit
    msg("효과가 굉장했다!") if eff > 1
    msg("효과가 별로인 듯하다...") if eff < 1
  end

  def apply_effect(user, target, move)
    case move.effect
    when :atk_down then change_stage(target, 0, -1)
    when :def_down then change_stage(target, 1, -1)
    when :atk_up   then change_stage(user, 0, 1)
    when :def_up   then change_stage(user, 1, 1)
    else msg("하지만 아무 일도 일어나지 않았다!")
    end
  end

  def change_stage(mon, i, n)
    st = stage_of(mon)
    stat = ["공격", "방어"][i]
    if (n > 0 and st[i] >= 6) or (n < 0 and st[i] <= -6)
      msg(label(mon) + "의 " + j(stat, "은", "는") + " 더 이상 " + (n > 0 ? "오르지" : "떨어지지") + " 않는다!")
      return
    end
    st[i] += n
    msg(label(mon) + "의 " + j(stat, "이", "가") + " " + (n > 0 ? "올랐다!" : "떨어졌다!"))
  end

  #--------------------------------------------------------------------------
  # 쓰러짐 처리
  #--------------------------------------------------------------------------
  def check_faint
    if @enemy.fainted? and @enemy_sprite.visible
      anim_faint(@enemy_sprite)
      msg(label(@enemy) + "은(는) 쓰러졌다!")
      give_exp_all
      next_enemy
    end
    return if @result
    if @actor.fainted? and @actor_sprite.visible
      anim_faint(@actor_sprite)
      msg(j(@actor.name, "은", "는") + " 쓰러졌다!")
      if $game_party.first_able_monster == nil
        lose
      else
        mon = choose_party(true)
        send_out_actor(mon)
      end
    end
  end

  def next_enemy
    idx = @enemies.index(@enemy) + 1
    if idx >= @enemies.size
      win
      return
    end
    @enemy = @enemies[idx]
    @enemy_stage = [0, 0]
    @participants = [@actor]
    $game_party.mon_see(@enemy.species)
    msg(j(@trainer, "은", "는") + " " + j(@enemy.name, "을", "를") + " 내보냈다!", false)
    anim_send_out(@enemy_sprite, @enemy, ENEMY_POS)
    @enemy_window.set(@enemy)
    wait(20)
  end

  def win
    @result = :win
    return if @wild
    $game_system.me_play($game_system.battle_end_me)
    msg(j(@trainer, "와", "과") + "의 승부에서 이겼다!")
    if @money > 0
      $game_party.gain_gold(@money)
      msg("상금으로 " + @money.to_s + " " + $data_system.words.gold + "을(를) 받았다!")
    end
  end

  def lose
    @result = :lose
    if @can_lose
      msg("승부에서 졌다...")
    else
      msg("싸울 수 있는 몬스터가 없다...")
      msg("눈앞이 캄캄해졌다!")
    end
  end

  #--------------------------------------------------------------------------
  # 경험치 / 레벨업 / 기술 습득
  #--------------------------------------------------------------------------
  def give_exp_all
    alive = @participants.select { |m| !m.fainted? and $game_party.monsters.include?(m) }
    return if alive.empty?
    total = @enemy.data[:exp] * @enemy.level / 7
    total = total * 3 / 2 unless @wild
    share = [total / alive.size, 1].max
    for mon in alive
      give_exp(mon, share)
    end
  end

  def give_exp(mon, amount)
    return if mon.level >= MonConfig::MAX_LEVEL
    mon.exp += amount
    msg(j(mon.name, "은", "는") + " 경험치 " + amount.to_s + "을(를) 얻었다!")
    @actor_window.refresh if mon == @actor
    while mon.can_level_up?
      mon.level_up!
      if mon == @actor
        @actor_window.set(mon)
      end
      MonConfig.play_me(MonConfig::LEVELUP_ME)
      msg(j(mon.name, "은", "는") + " 레벨 " + j(mon.level.to_s, "으로", "로") + " 올랐다!")
      @leveled.push(mon) unless @leveled.include?(mon)
      for mid in mon.moves_at(mon.level)
        try_learn(mon, mid)
      end
    end
  end

  def try_learn(mon, mid)
    return if mon.has_move?(mid)
    mname = MonData.move(mid)[:name]
    if mon.learn_move(mid)
      msg(j(mon.name, "은", "는") + " 새로 " + j(mname, "을", "를") + " 배웠다!")
      return
    end
    msg(j(mon.name, "은", "는") + " " + j(mname, "을", "를") + " 배우고 싶어 한다...")
    msg("하지만 기술을 4개까지만 기억할 수 있다! 어떤 기술을 잊게 할까?")
    names = []
    for m in mon.moves
      names.push(m.name)
    end
    names.push(mname + " 포기")
    win = Window_Command.new(240, names)
    win.x = 200
    win.y = 80
    win.z = 200
    idx = nil
    loop do
      Graphics.update
      Input.update
      win.update
      if Input.trigger?(Input::C)
        $game_system.se_play($data_system.decision_se)
        idx = win.index
        break
      end
      if Input.trigger?(Input::B)
        $game_system.se_play($data_system.cancel_se)
        idx = names.size - 1
        break
      end
    end
    win.dispose
    if idx == names.size - 1
      msg(j(mon.name, "은", "는") + " 결국 " + j(mname, "을", "를") + " 배우지 않았다.")
      return
    end
    old = mon.moves[idx].name
    mon.replace_move(idx, mid)
    msg("1, 2, 3... 짠! " + j(mon.name, "은", "는") + " " + j(old, "을", "를") + " 깨끗이 잊었다!")
    msg("그리고 " + j(mname, "을", "를") + " 배웠다!")
  end

  #--------------------------------------------------------------------------
  # 포획
  #--------------------------------------------------------------------------
  def throw_ball(item_id)
    item = $data_items[item_id]
    unless @wild
      msg("트레이너의 몬스터에게는 던질 수 없다!")
      return
    end
    $game_party.lose_item(item_id, 1)
    msg(j(item.name, "을", "를") + " 던졌다!", false)
    # 던지기 연출
    sx, sy = ACTOR_POS[0], ACTOR_POS[1] - 80
    ex, ey = ENEMY_POS[0], ENEMY_POS[1] - 60
    @ball_sprite.visible = true
    for i in 0..20
      r = i / 20.0
      @ball_sprite.x = sx + (ex - sx) * r
      @ball_sprite.y = sy + (ey - sy) * r - Math.sin(r * Math::PI) * 80
      @ball_sprite.angle = i * 36
      update_basic
    end
    @ball_sprite.angle = 0
    @enemy_sprite.color = Color.new(255, 255, 255, 200)
    anim_withdraw(@enemy_sprite)
    @enemy_sprite.color = Color.new(0, 0, 0, 0)
    for i in 0..10
      @ball_sprite.y = ey + (ENEMY_POS[1] - 12 - ey) * i / 10
      update_basic
    end
    # 판정
    bonus = MonConfig::BALL_ITEMS[item_id]
    rate = MonData.species(@enemy.species)[:catch]
    a = ((3.0 * @enemy.maxhp - 2.0 * @enemy.hp) * rate * bonus / (3.0 * @enemy.maxhp)).to_i
    caught = (a >= 255 or rand(255) < a)
    shakes = (caught ? 3 : rand(3))
    for s in 0...shakes
      wait(20)
      for d in [-20, 20, 0]
        @ball_sprite.angle = d
        wait(5)
      end
    end
    wait(20)
    if caught
      MonConfig.play_me(MonConfig::CATCH_ME)
      msg("신난다! 야생 " + j(@enemy.name, "을", "를") + " 잡았다!")
      if $game_party.add_monster(@enemy) == :box
        msg(j(@enemy.name, "은", "는") + " 박스로 전송되었다!")
      end
      @result = :catch
      return
    end
    @ball_sprite.visible = false
    anim_send_out(@enemy_sprite, @enemy, ENEMY_POS)
    text = ["아아! 몬스터가 나와 버렸다!", "아깝다! 거의 잡았는데!", "아아! 조금만 더하면 잡을 수 있었는데!"]
    msg(text[shakes])
  end

  #--------------------------------------------------------------------------
  # 회복약
  #--------------------------------------------------------------------------
  def use_heal(item_id, target)
    item = $data_items[item_id]
    $game_party.lose_item(item_id, 1)
    $game_system.se_play($data_system.decision_se)
    healed = target.heal_hp(MonConfig::HEAL_ITEMS[item_id])
    wait_hp
    msg(j(item.name, "을", "를") + " 사용했다! " + target.name + "의 HP가 " + healed.to_s + " 회복되었다!")
  end

  #--------------------------------------------------------------------------
  # 도망
  #--------------------------------------------------------------------------
  def try_escape
    @escape_tries += 1
    return true if @actor.speed >= @enemy.speed
    chance = @actor.speed * 128 / [@enemy.speed, 1].max + 30 * @escape_tries
    return rand(256) < chance
  end

  #--------------------------------------------------------------------------
  # 진화 (전투 종료 후)
  #--------------------------------------------------------------------------
  def evolution_phase
    for mon in @leveled
      target = mon.evolution_target
      next if target == nil or mon.fainted?
      for w in @windows
        w.visible = false
      end
      @enemy_sprite.visible = false
      @ball_sprite.visible = false
      @actor_sprite.visible = false
      @message.visible = true
      sprite = @actor_sprite
      set_sprite(sprite, mon, [320, 300])
      sprite.mirror = false
      old_name = mon.name
      msg("어라...? " + old_name + "의 모습이...!", false)
      new_bmp = MonGraphics.bitmap(target)
      old_bmp = sprite.bitmap
      for i in 0...40
        sprite.color = Color.new(255, 255, 255, [i * 8, 255].min)
        sprite.bitmap = (i >= 20 and i % (40 - i > 8 ? 6 : 2) < 1) ? new_bmp : old_bmp
        sprite.ox = sprite.bitmap.width / 2
        sprite.oy = sprite.bitmap.height
        update_basic
      end
      mon.evolve!(target)
      sprite.bitmap = new_bmp
      sprite.ox = new_bmp.width / 2
      sprite.oy = new_bmp.height
      for i in 0...20
        sprite.color = Color.new(255, 255, 255, 255 - i * 13)
        update_basic
      end
      sprite.color = Color.new(0, 0, 0, 0)
      $game_party.mon_catch(target)
      MonConfig.play_me(MonConfig::EVOLVE_ME)
      msg("축하합니다! " + j(old_name, "은", "는") + " " + j(mon.data[:name], "으로", "로") + " 진화했다!")
      for mid in mon.moves_at(mon.level)
        try_learn(mon, mid)
      end
      sprite.mirror = true
    end
  end

  #--------------------------------------------------------------------------
  # 종료
  #--------------------------------------------------------------------------
  def finish
    code = { :win => 1, :lose => 2, :escape => 3, :catch => 4 }[@result]
    Mon.set_result(code)
    $game_system.bgm_play($game_temp.map_bgm)
    if @result == :lose
      if @can_lose
        # 패배해도 이벤트 계속: 몬스터 체력만 1 로
        for m in $game_party.monsters
          m.hp = 1 if m.fainted?
        end
      else
        whiteout
        return
      end
    end
    $scene = Scene_Map.new
  end

  def whiteout
    point = MonConfig::WHITEOUT_POINT
    if point == nil
      $scene = Scene_Gameover.new
      return
    end
    Mon.heal
    $game_party.lose_gold($game_party.gold / 2)
    $game_system.map_interpreter.clear if $game_system.map_interpreter.running?
    $game_temp.player_transferring = true
    $game_temp.player_new_map_id    = point[0]
    $game_temp.player_new_x         = point[1]
    $game_temp.player_new_y         = point[2]
    $game_temp.player_new_direction = 2
    $scene = Scene_Map.new
  end
end
#==============================================================================
# ■ [몬스터 시스템 05] 파티 / 박스(PC) / 스타팅 선택 / 도감 화면
#==============================================================================

#==============================================================================
# ■ Scene_MonParty : 파티 확인 · 순서 바꾸기
#==============================================================================
class Scene_MonParty
  def main
    if $game_party.monsters.empty?
      $game_system.se_play($data_system.buzzer_se)
      $scene = Scene_Map.new
      return
    end
    @list = Window_MonParty.new(0, 0, nil, 280)
    @list.active = true
    @help = Window_MonHelp.new(0, 416, 280)
    @help.set_text("결정: 순서 바꾸기")
    @summary = Window_MonSummary.new(280, 0, 360, 480)
    @spacer = Window_Base.new(0, @list.height, 280, 416 - @list.height)
    Graphics.transition
    loop do
      Graphics.update
      Input.update
      update
      break if $scene != self
    end
    Graphics.freeze
    for w in [@list, @help, @summary, @spacer]
      w.dispose
    end
  end

  def update
    @list.update
    @summary.set(@list.mon)
    if Input.trigger?(Input::B)
      $game_system.se_play($data_system.cancel_se)
      if @list.mark_index >= 0
        @list.mark_index = -1
        @list.refresh
        @help.set_text("결정: 순서 바꾸기")
      else
        $scene = Scene_Map.new
      end
      return
    end
    if Input.trigger?(Input::C)
      $game_system.se_play($data_system.decision_se)
      if @list.mark_index < 0
        @list.mark_index = @list.index
        @help.set_text("어디로 옮길까요?")
      else
        party = $game_party.monsters
        a = @list.mark_index
        b = @list.index
        party[a], party[b] = party[b], party[a]
        @list.mark_index = -1
        @help.set_text("결정: 순서 바꾸기")
      end
      @list.refresh
    end
  end
end

#==============================================================================
# ■ Scene_MonPC : 박스에 맡기기 / 꺼내기
#==============================================================================
class Scene_MonPC
  def main
    @command = Window_Command.new(200, ["꺼낸다", "맡긴다", "그만둔다"])
    @command.x = 0
    @command.y = 0
    @help = Window_MonHelp.new(200, 0, 440)
    @help.set_text("박스에 맡긴 몬스터: " + $game_party.mon_box.size.to_s + "마리")
    @summary = Window_MonSummary.new(280, 64, 360, 416)
    @summary.visible = false
    @list = nil
    @mode = nil
    Graphics.transition
    loop do
      Graphics.update
      Input.update
      update
      break if $scene != self
    end
    Graphics.freeze
    @list.dispose if @list
    @command.dispose
    @help.dispose
    @summary.dispose
  end

  def open_list(mode)
    @mode = mode
    data = (mode == :withdraw ? $game_party.mon_box : $game_party.monsters)
    if data.empty?
      $game_system.se_play($data_system.buzzer_se)
      return
    end
    @list = Window_MonBox.new(0, 64, data)
    @command.active = false
    @summary.visible = true
    @help.set_text(mode == :withdraw ? "누구를 꺼낼까요?" : "누구를 맡길까요?")
  end

  def close_list
    @list.dispose
    @list = nil
    @command.active = true
    @summary.visible = false
    @help.set_text("박스에 맡긴 몬스터: " + $game_party.mon_box.size.to_s + "마리")
  end

  def update
    if @list
      update_list
      return
    end
    @command.update
    if Input.trigger?(Input::B)
      $game_system.se_play($data_system.cancel_se)
      $scene = Scene_Map.new
      return
    end
    if Input.trigger?(Input::C)
      $game_system.se_play($data_system.decision_se)
      case @command.index
      when 0 then open_list(:withdraw)
      when 1 then open_list(:deposit)
      when 2 then $scene = Scene_Map.new
      end
    end
  end

  def update_list
    @list.update
    @summary.set(@list.mon)
    if Input.trigger?(Input::B)
      $game_system.se_play($data_system.cancel_se)
      close_list
      return
    end
    return unless Input.trigger?(Input::C)
    mon = @list.mon
    if @mode == :withdraw
      if $game_party.monsters.size >= MonConfig::MAX_PARTY
        $game_system.se_play($data_system.buzzer_se)
        @help.set_text("파티가 가득 찼습니다!")
        return
      end
      $game_party.mon_box.delete(mon)
      $game_party.monsters.push(mon)
    else
      others = $game_party.monsters.select { |m| m != mon and !m.fainted? }
      if others.empty?
        $game_system.se_play($data_system.buzzer_se)
        @help.set_text("싸울 수 있는 몬스터가 한 마리는 있어야 합니다!")
        return
      end
      $game_party.monsters.delete(mon)
      $game_party.mon_box.push(mon)
    end
    $game_system.se_play($data_system.decision_se)
    close_list
  end
end

class Window_MonBox < Window_Selectable
  def initialize(x, y, data)
    super(x, y, 280, 416)
    @data = data
    self.index = 0
    self.active = true
    refresh
  end

  def mon; return @data[self.index]; end

  def refresh
    self.contents.dispose if self.contents != nil
    @item_max = @data.size
    self.contents = Bitmap.new(width - 32, [@item_max, 1].max * 32)
    for i in 0...@item_max
      m = @data[i]
      self.contents.font.color = normal_color
      self.contents.draw_text(4, i * 32, 160, 32, m.name)
      self.contents.draw_text(160, i * 32, 84, 32, "Lv" + m.level.to_s, 2)
    end
  end
end

#==============================================================================
# ■ Scene_MonStarter : 스타팅 몬스터 고르기
#==============================================================================
class Scene_MonStarter
  POS_X = [140, 320, 500]

  def main
    @back = Sprite.new
    @back.bitmap = Bitmap.new(640, 480)
    MonGraphics.vgradient(@back.bitmap, 0, 0, 640, 480, Color.new(60, 16, 24), Color.new(16, 8, 16))
    for x in POS_X
      MonGraphics.fill_ellipse(@back.bitmap, x, 236, 70, 16, Color.new(255, 255, 255, 40))
    end
    @sprites = []
    for i in 0...3
      s = Sprite.new
      s.bitmap = MonGraphics.bitmap(MonConfig::STARTERS[i])
      s.ox = s.bitmap.width / 2
      s.oy = s.bitmap.height
      s.x = POS_X[i]
      s.y = 240
      @sprites.push(s)
    end
    @info = Window_MonHelp.new(0, 288, 640, 192)
    @index = 0
    @confirm = nil
    @frame = 0
    refresh_info
    Graphics.transition
    loop do
      Graphics.update
      Input.update
      update
      break if $scene != self
    end
    Graphics.freeze
    @confirm.dispose if @confirm
    @info.dispose
    for s in @sprites
      s.dispose
    end
    @back.bitmap.dispose
    @back.dispose
  end

  def refresh_info
    d = MonData.species(MonConfig::STARTERS[@index])
    types = []
    for t in d[:types]
      types.push(MonData.type_name(t))
    end
    @info.set_text(d[:name] + "  [" + types.join("/") + " 타입]\n" + d[:desc] +
                   "\n\n←→: 고르기   결정: 선택")
  end

  def update
    @frame += 1
    for i in 0...3
      sel = (i == @index)
      @sprites[i].opacity = (sel ? 255 : 120)
      @sprites[i].y = 240 - (sel ? (Math.sin(@frame / 8.0).abs * 10).to_i : 0)
    end
    if @confirm
      update_confirm
      return
    end
    if Input.repeat?(Input::RIGHT) or Input.repeat?(Input::LEFT)
      $game_system.se_play($data_system.cursor_se)
      @index = (@index + (Input.repeat?(Input::RIGHT) ? 1 : 2)) % 3
      refresh_info
    end
    if Input.trigger?(Input::C)
      $game_system.se_play($data_system.decision_se)
      name = MonData.species(MonConfig::STARTERS[@index])[:name]
      @info.set_text(MonData.josa(name, "으로", "로") + " 하시겠습니까?")
      @confirm = Window_Command.new(160, ["예", "아니요"])
      @confirm.x = 460
      @confirm.y = 300
      @confirm.z = 200
    end
  end

  def update_confirm
    @confirm.update
    cancel = Input.trigger?(Input::B)
    if Input.trigger?(Input::C) and @confirm.index == 0
      $game_system.se_play($data_system.decision_se)
      Mon.give(MonConfig::STARTERS[@index], MonConfig::STARTER_LEVEL)
      if MonConfig::STARTER_VARIABLE > 0
        $game_variables[MonConfig::STARTER_VARIABLE] = @index + 1
        $game_map.need_refresh = true
      end
      $scene = Scene_Map.new
      return
    end
    if cancel or (Input.trigger?(Input::C) and @confirm.index == 1)
      $game_system.se_play($data_system.cancel_se)
      @confirm.dispose
      @confirm = nil
      refresh_info
    end
  end
end

#==============================================================================
# ■ Scene_MonDex : 도감
#==============================================================================
class Window_MonDexList < Window_Selectable
  def initialize
    super(0, 64, 280, 416)
    @item_max = MonData::DEX_ORDER.size
    self.contents = Bitmap.new(width - 32, @item_max * 32)
    self.index = 0
    self.active = true
    refresh
  end

  def species; return MonData::DEX_ORDER[self.index]; end

  def refresh
    self.contents.clear
    for i in 0...@item_max
      sp = MonData::DEX_ORDER[i]
      seen = $game_party.mon_seen.include?(sp)
      caught = $game_party.mon_caught.include?(sp)
      self.contents.font.color = (seen ? normal_color : disabled_color)
      self.contents.draw_text(4, i * 32, 60, 32, sprintf("%03d", i + 1))
      self.contents.draw_text(60, i * 32, 160, 32, seen ? MonData.species(sp)[:name] : "？？？")
      if caught
        self.contents.blt(220, i * 32 + 4, MonGraphics.ball_bitmap, Rect.new(0, 0, 24, 24))
      end
    end
  end
end

class Window_MonDexInfo < Window_Base
  def initialize
    super(280, 64, 360, 416)
    self.contents = Bitmap.new(width - 32, height - 32)
  end

  def set(sp)
    return if @sp == sp
    @sp = sp
    self.contents.clear
    unless $game_party.mon_seen.include?(sp)
      self.contents.font.color = disabled_color
      self.contents.draw_text(0, 160, contents.width, 32, "아직 만나지 못했다", 1)
      return
    end
    d = MonData.species(sp)
    bmp = MonGraphics.bitmap(sp)
    self.contents.stretch_blt(Rect.new(88, 0, 152, 152), bmp, bmp.rect)
    self.contents.font.color = normal_color
    self.contents.draw_text(0, 156, contents.width, 32, d[:name], 1)
    for i in 0...d[:types].size
      draw_mon_type(d[:types][i], 100 + i * 70 + (d[:types].size == 1 ? 35 : 0), 188)
    end
    if $game_party.mon_caught.include?(sp)
      self.contents.font.size = 18
      draw_mon_text_lines(d[:desc], 0, 232, contents.width, 24)
      self.contents.font.size = Font.default_size
    else
      self.contents.font.color = disabled_color
      self.contents.draw_text(0, 232, contents.width, 32, "잡으면 자세한 정보가 기록된다", 1)
    end
  end
end

class Scene_MonDex
  def main
    @head = Window_MonHelp.new(0, 0, 640)
    @head.set_text("몬스터 도감    발견 " + $game_party.mon_seen.size.to_s +
                   "  /  포획 " + $game_party.mon_caught.size.to_s)
    @list = Window_MonDexList.new
    @info = Window_MonDexInfo.new
    Graphics.transition
    loop do
      Graphics.update
      Input.update
      @list.update
      @info.set(@list.species)
      if Input.trigger?(Input::B)
        $game_system.se_play($data_system.cancel_se)
        $scene = Scene_Map.new
      end
      break if $scene != self
    end
    Graphics.freeze
    @head.dispose
    @list.dispose
    @info.dispose
  end
end
#==============================================================================
# ■ [몬스터 시스템 06] 맵 연동
#------------------------------------------------------------------------------
#  · 풀숲(지형 태그) 야생 조우
#  · Mon.xxx 로 예약된 화면 호출 처리
#  · 이벤트 실행 중 전투가 끝날 때까지 다음 명령을 멈춤
#    (그래서 전투 직후 "조건 분기: 변수 [결과] == 1" 로 승패 분기 가능)
#  · 단축키로 파티 / 도감 열기
#==============================================================================

class Interpreter
  alias mon_execute_command execute_command
  def execute_command
    return false if $game_temp.mon_call != nil
    return mon_execute_command
  end
end

class Game_Player < Game_Character
  alias mon_increase_steps increase_steps
  def increase_steps
    mon_increase_steps
    mon_check_encounter
  end

  def mon_check_encounter
    return if $game_temp.mon_call != nil or @move_route_forcing
    return if $game_system.map_interpreter.running?
    return if $DEBUG and Input.press?(Input::CTRL)   # 테스트 플레이: Ctrl 누르면 조우 없음
    return if $game_party.first_able_monster == nil
    table = MonConfig::ENCOUNTERS[$game_map.map_id]
    return if table == nil or table.empty?
    return unless terrain_tag == MonConfig::GRASS_TERRAIN_TAG
    return unless rand(MonConfig::ENCOUNTER_RATE) == 0
    total = 0
    for e in table
      total += e[3]
    end
    r = rand(total)
    for sp, min, max, w in table
      if r < w
        Mon.wild(sp, min + rand(max - min + 1))
        return
      end
      r -= w
    end
  end
end

class Scene_Map
  alias mon_update update
  def update
    mon_update
    return if $scene != self
    return if $game_player.moving? or $game_temp.message_window_showing
    if $game_temp.mon_call != nil
      call = $game_temp.mon_call
      $game_temp.mon_call = nil
      mon_open(call)
      return
    end
    return if $game_system.map_interpreter.running?
    if Input.trigger?(MonConfig::PARTY_KEY)
      $game_system.se_play($data_system.decision_se)
      mon_open([:party])
    elsif Input.trigger?(MonConfig::DEX_KEY)
      $game_system.se_play($data_system.decision_se)
      mon_open([:dex])
    end
  end

  def mon_open(call)
    $game_player.straighten
    case call[0]
    when :battle
      $game_temp.map_bgm = $game_system.playing_bgm
      $game_system.bgm_stop
      $game_system.se_play($data_system.battle_start_se)
      $game_system.bgm_play($game_system.battle_bgm)
      $scene = Scene_MonBattle.new(call[1])
    when :party   then $scene = Scene_MonParty.new
    when :pc      then $scene = Scene_MonPC.new
    when :starter then $scene = Scene_MonStarter.new
    when :dex     then $scene = Scene_MonDex.new
    end
  end
end

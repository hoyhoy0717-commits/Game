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

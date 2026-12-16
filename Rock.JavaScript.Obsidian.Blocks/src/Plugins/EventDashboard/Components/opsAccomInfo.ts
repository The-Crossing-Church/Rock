import { defineComponent, PropType } from "vue";
import RockField from "@Obsidian/Controls/rockField.obs"
import RockLabel from "@Obsidian/Controls/rockLabel.obs"
import imageDisplay from "./imageDisplay"

type ListItem = {
  text: string,
  description: string,
  value: string
}

export default defineComponent({
    name: "EventDashboard.Components.Modal.OpsAccomInfo",
    components: {
      "rck-field": RockField,
      "rck-lbl": RockLabel,
      "tcc-img": imageDisplay
    },
    props: {
      details: Object,
      rooms: Array,
      drinks: Array,
      inventory: Array,
      needsCatering: Boolean,
      requestValidation: Object,
      index: Number
    },
    setup() {

    },
    data() {
        return {
          
        };
    },
    computed: {
      opsAttrs() {
        let attrs = [] as any[]
        if(this.details?.attributes && this.details.attributeValues) {
          for(let key in this.details.attributes) {
            let attr = this.details.attributes[key]
            let item = { attr: attr, value: "", changeValue: "", class: "", errors: [] as any[] }
            let categories = attr.categories.map((c: any) => c.name)
            if(categories.includes("Event Ops Requests")) {
              item.value = this.details.attributeValues[key]
              if(this.details.changes && this.details.changes.attributeValues[key] != this.details.attributeValues[key]) {
                item.changeValue = this.details.changes.attributeValues[key]
                item.class = 'text-red'
              }
              if(key == 'AdditionalSetupImages') {
                let matrix = JSON.parse(item.value)
                if(matrix.matrixItems) {
                  item.value = matrix.matrixItems.map(mi => mi.editValues.Image)
                }
                if(this.details.changes && this.details.changes.attributeValues[key] != this.details.attributeValues[key]) {
                  matrix = JSON.parse(item.changeValue)
                  if(matrix.matrixItems) {
                    item.changeValue = matrix.matrixItems.map(mi => mi.editValues.Image)
                  }
                  if(JSON.stringify(item.value) == JSON.stringify(item.changeValue)) {
                    item.class = ''
                    item.changeValue = ''
                  }
                }
              }
              // if(this.needsCatering && categories.includes("Event Catering")) {
              //   continue
              // }
              if(this.details?.attributeValues?.NeedsOpsAccommodations == 'False' && key != 'NeedsOpsAccommodations') {
                continue
              }
              if(!this.sectionIsValid && this.requestValidation) {
                let errs = [] as any[]
                this.requestValidation?.errors?.forEach(err => { 
                  let errorsApply = false
                  if(err.ref.includes("_")) {
                    let idx = err.ref.split("_")[1]
                    if(idx == this.index) {
                      errorsApply = true
                    }
                  } else {
                    errorsApply = true
                  }
                  if(errorsApply) {
                    errs.push(...err.errors.filter(e => {
                      return e.name == item.attr.key
                    }))
                  }
                })
                if(errs && errs.length > 0) {
                  item.class += ' label-red'
                  item.errors = errs
                }
              } 
              attrs.push(item)
            }
          }
        }
        return attrs.sort((a,b) => a.attr.order - b.attr.order)
      },
      sectionIsValid() {
        if(this.requestValidation?.invalidSections) {
          if(this.requestValidation.invalidSections.includes("Ops")) {
            let errs = this.opsAttrs.map(i => i.errors).flat()
            if(errs.length > 0) {
              return false
            }
            return true
          } else {
            return true
          }
        }
        return false
      }
    },
    methods: {
      getSetUpDesc(value: string) {
        let selectedRoomsAttr = JSON.parse(this.details?.attributeValues.Rooms)
        let selectedGuids = selectedRoomsAttr.value.split(",")
        let selectedRooms = this.rooms?.filter((r: any) => {
          return selectedGuids.includes(r.guid)
        }) as any
        let val = value.includes('[') ? JSON.parse(value) : []
        let setup = [] as any[]
        if(selectedRooms && selectedRooms.length > 0) {
          for(let i = 0; i < selectedRooms.length; i++) {
            let obj = { 
              room: selectedRooms[i].value, 
              items: val.filter((v: any) => { 
                return v.Room == selectedRooms[i].guid 
              }).map((v: any) => {
                if(v.NumberofTables == 0 && v.NumberofChairs == 0) {
                  return 'Empty room.'
                } 
                if(v.NumberofTables == 0) {
                  return `${v.NumberofChairs} chairs.`
                }
                return `${v.NumberofTables} ${v.NeedsTablecloths == 'True' ? 'Clothed ' : ''}${v.TypeofTable} ${parseInt(v.NumberofTables) > 1 ? 'tables' : 'table'} with ${v.NumberofChairs} chairs each.`
              })
            }
            setup.push(obj)
          }
        }
        return setup
      },
      getDrinkInfo(value: string) {
        if(value) {
          let item = JSON.parse(value) as ListItem
          let guids = item.value.split(",")
          let selectedDrinks = this.drinks?.filter((d: any) => {
            return guids.includes(d.guid)
          })
          let expectedAttendance = this.details?.attributeValues.ExpectedAttendance
          if(selectedDrinks && selectedDrinks.length > 0) {
            return selectedDrinks.map((d: any) => { 
              let amount = Math.ceil(expectedAttendance/d.attributeValues.NumberofPeople.value)
              let term = amount > 1 ? d.attributeValues.UnitTerm.value + "s" : d.attributeValues.UnitTerm.value
              return `${d.value}` 
              // return `${d.value}: ${amount} ${term}` 
            })
          }
        }
        return []
      },
      getOpsInventory(value: string) {
        if(value) {
          let inv = JSON.parse(value)
          for(let i=0; i < inv.length; i++) {
            this.inventory?.forEach((item: any) => {
              if(item.guid == inv[i].InventoryItem) {
                inv[i].ItemName = item.value
                if(inv[i].QuantityNeeded > 1) {
                  if(inv[i].ItemName[item.value.length - 1] != "s") {
                    inv[i].ItemName = item.value + "s"
                  } 
                } else {
                  if(inv[i].ItemName[item.value.length - 1] == "s") {
                    inv[i].ItemName = item.value.substring(0, item.value.length - 1)
                  }
                }
              }
            })
          }
          return inv
        }
        return []
      },
      getDeliveryInfo(info: string) {
        if(info) {
          return info.split('\n')
        }
        return []
      },
    },
    watch: {
      
    },
    mounted() {
      
    },
    template: `
<div>
  <h4 class="text-accent">
    Ops Accomodations Information
    <i v-if="sectionIsValid" class="fa fa-check-circle text-accent ml-2"></i>
    <i v-else-if="!sectionIsValid" class="fa fa-exclamation-circle text-inprogress ml-2"></i>
  </h4>
  <div class="row row-eq-height">
    <div class="col col-xs-12 col-md-6" v-for="av in opsAttrs">
      <template v-if="av.attr.key =='RoomSetUp'">
        <template v-if="av.changeValue != ''">
          <div class="form-group static-control">
            <div class="row mb-2">
              <div class="col col-xs-6">
                <rck-lbl :class="av.class">{{av.attr.name}}</rck-lbl>
                <div class="text-red">
                  <div v-for="su in getSetUpDesc(av.value)" :key="su.room">
                    <template v-if="su.items.length > 0">
                      <b>{{su.room}}:</b> Custom Setup <br/>
                      <div v-for="(i, idx) in su.items" :key="idx">
                        {{i}}
                      </div>
                    </template>
                    <template v-else>
                      <b>{{su.room}}:</b> Standard Setup
                    </template>
                  </div>
                </div>
              </div>
              <div class="col col-xs-6">
                <br/>
                <div class="text-primary">
                  <div v-for="su in getSetUpDesc(av.changeValue)" :key="su.room">
                    <template v-if="su.items.length > 0">
                      <b>{{su.room}}:</b> Custom Setup <br/>
                      <div v-for="(i, idx) in su.items" :key="idx">
                        {{i}}
                      </div>
                    </template>
                    <template v-else>
                      <b>{{su.room}}:</b> Standard Setup
                    </template>
                  </div>
                </div>
              </div>
            </div>
          </div>
        </template>
        <template v-else>
          <div class="mb-2">
            <div class="form-group static-control">
              <rck-lbl :class="av.class">{{av.attr.name}}</rck-lbl>
              <div v-for="su in getSetUpDesc(av.value)" :key="su.room">
                <template v-if="su.items.length > 0">
                  <b>{{su.room}}:</b> Custom Setup <br/>
                  <div v-for="(i, idx) in su.items" :key="idx">
                    {{i}}
                  </div>
                </template>
                <template v-else>
                  <b>{{su.room}}:</b> Standard Setup
                </template>
              </div>
            </div>
          </div>
        </template>
      </template>
      <template v-else-if="av.attr.key == 'Drinks'">
        <template v-if="av.changeValue != ''">
          <div class="form-group static-control">
            <div class="row mb-2">
              <div class="col col-xs-6">
                <rck-lbl :class="av.class">{{av.attr.name}}</rck-lbl>
                <div v-for="(d, idx) in getDrinkInfo(av.value)" :key="idx" class="text-red">{{d}}</div>
              </div>
              <div class="col col-xs-6">
                <div v-for="(d, idx) in getDrinkInfo(av.changeValue)" :key="idx" class="text-primary">{{d}}</div>
              </div>
            </div>
          </div>
        </template>
        <template v-else>
          <div class="mb-2">
            <div class="form-group static-control">
              <rck-lbl :class="av.class">{{av.attr.name}}</rck-lbl>
              <div v-for="(d, idx) in getDrinkInfo(av.value)" :key="idx">{{d}}</div>
            </div>
          </div>
        </template>
      </template>
      <template v-else-if="av.attr.key == 'OpsInventory'">
        <template v-if="av.changeValue != ''">
          <div class="form-group static-control">
            <div class="row mb-2">
              <div class="col col-xs-6">
                <rck-lbl :class="av.class">{{av.attr.name}}</rck-lbl>
                <div class="text-red">
                  <ul v-if="av.value">
                    <li v-for="(val, idx) in getOpsInventory(av.value)" :key="val.InventoryItem">
                      {{val.QuantityNeeded}} {{val.ItemName}}
                      <ul v-if="val.InventoryDelivery != ''">
                        <li v-for="(delivery, dIdx) in getDeliveryInfo(val.InventoryDelivery)" :key="dIdx">
                          {{delivery}}
                        </li>
                      </ul>
                    </li>
                  </ul>
                  <div v-else>Empty</div>
                </div>
              </div>
              <div class="col col-xs-6 hidden-label">
                <rck-lbl>{{av.attr.name}}</rck-lbl>
                <div class="text-primary">
                  <ul v-if="av.changeValue">
                    <li v-for="(val, idx) in getOpsInventory(av.changeValue)" :key="val.InventoryItem">
                      {{val.QuantityNeeded}} {{val.ItemName}}
                      <ul v-if="val.InventoryDelivery != ''">
                        <li v-for="(delivery, dIdx) in getDeliveryInfo(val.InventoryDelivery)" :key="dIdx">
                          {{delivery}}
                        </li>
                      </ul>
                    </li>
                  </ul>
                  <div v-else>Empty</div>
                </div>
              </div>
            </div>
          </div>
        </template>
        <template v-else>
          <div class="mb-2">
            <div class="form-group static-control">
              <rck-lbl :class="av.class">{{av.attr.name}}</rck-lbl>
              <div>
                <ul>
                  <li v-for="i in getOpsInventory(av.value)" :key="i.InventoryItem">
                    {{i.QuantityNeeded}} {{i.ItemName}}
                    <ul v-if="i.InventoryDelivery != ''">
                      <li v-for="(delivery, dIdx) in getDeliveryInfo(i.InventoryDelivery)" :key="dIdx">
                        {{delivery}}
                      </li>
                    </ul>
                  </li>
                </ul>
              </div>
            </div>
          </div>
        </template>
      </template>
      <template v-else-if="av.attr.key == 'SetupImage'">
        <template v-if="av.changeValue != ''">
          <div class="form-group static-control">
            <rck-lbl :class="av.class">{{av.attr.name}}</rck-lbl>
            <div class="row mb-2">
              <div class="col col-xs-6">
                <tcc-img :value="av.value"></tcc-img>
              </div>
              <div class="col col-xs-6">
                <tcc-img :value="av.changeValue"></tcc-img>
              </div>
            </div>
          </div>
        </template>
        <template v-else>
          <div class="mb-2">
            <div class="form-group static-control">
              <rck-lbl :class="av.class">{{av.attr.name}}</rck-lbl>
              <tcc-img :value="av.value"></tcc-img>
            </div>
          </div>
        </template>
      </template>
      <template v-else-if="av.attr.key == 'AdditionalSetupImages'">
        <template v-if="av.changeValue != ''">
          <div class="form-group static-control">
            <rck-lbl :class="av.class">{{av.attr.name}}</rck-lbl>
            <div class="row mb-2">
              <div class="col col-xs-6">
                <div :class="av.class" v-if="!av.value || av.value.length == 0">Empty</div>
                <tcc-img v-else v-for="(img, idx) in av.value" :value="img" :key="'img_' + idx"></tcc-img>
              </div>
              <div class="col col-xs-6">
                <div class="text-primary" v-if="!av.changeValue || av.changeValue.length == 0">Empty</div>
                <tcc-img v-else v-for="(img, idx) in av.changeValue" :value="img" :key="'new_img_' + idx"></tcc-img>
              </div>
            </div>
          </div>
        </template>
        <template v-else>
          <div class="mb-2">
            <div class="form-group static-control">
              <rck-lbl :class="av.class">{{av.attr.name}}</rck-lbl>
              <div>
                <div v-if="!av.value || av.value.length == 0">Empty</div>
                <tcc-img v-else v-for="img in av.value" :value="img" :key="'img_' + idx"></tcc-img>
              </div>
            </div>
          </div>
        </template>
      </template>
      <template v-else>
        <template v-if="av.changeValue != ''">
          <div class="row">
            <div class="col col-xs-6">
              <rck-field
                v-model="av.value"
                :attribute="av.attr"
                :class="av.class"
                :showEmptyValue="true"
              ></rck-field>
            </div>
            <div class="col col-xs-6">
              <rck-field
                v-model="av.changeValue"
                :attribute="av.attr"
                class="text-primary hidden-label"
                :showEmptyValue="true"
              ></rck-field>
            </div>
          </div>
        </template>
        <template v-else>
          <rck-field
            v-model="av.value"
            :attribute="av.attr"
            :showEmptyValue="true"
            :class="av.class"
          ></rck-field>
        </template>
      </template>
      <ul v-if="!sectionIsValid && av.errors.length > 0" class="field-error list-unstyled">
        <li
          v-for="(e, idx) in av.errors"
          :key="idx"
        >{{ e.text }}</li>
      </ul>
    </div>
  </div>
</div>
`
});
